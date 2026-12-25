using NumbersGoUp;
using NumbersGoUp.Local;
using NumbersGoUp.Models;
using NumbersGoUp.Services;
using NumbersGoUp.Utils;
using NumbersGoUpBase.Services;
using NumbersGoUpBase.Utils;
using System.Net;

namespace NGUInterface.Services
{
    /// <summary>One minute of trading. <paramref name="Time"/> is its start, as Unix milliseconds.</summary>
    public sealed record LiveBar(long Time, double Open, double High, double Low, double Close, long Volume);

    /// <summary>
    /// A stock's 1-minute bars of today's session, or of the last one while the market hasn't opened today, oldest first. Times are local.
    /// NextOpen is only set in that second case: nothing changes until then. For the whole portfolio the bars are its value, stocks and cash
    /// together, and Holdings the stocks in it.
    /// </summary>
    public sealed record LiveSession(string Symbol, DateTime Open, DateTime Close, DateTime? NextOpen, LiveBar[] Bars, LiveHolding[]? Holdings = null)
    {
        /// <summary>The Symbol of the whole portfolio.</summary>
        public const string PORTFOLIO = "the portfolio";
    }

    /// <summary>A stock in the portfolio. <paramref name="Weight"/> is its share of the portfolio's value.</summary>
    public sealed record LiveHolding(string Symbol, double Quantity, double OpenPrice, double Price, double Weight)
    {
        public double Value => Quantity * Price;
        /// <summary>What today's price change makes on the shares held now.</summary>
        public double Change => Quantity * (Price - OpenPrice);
        public double ChangeShare => OpenPrice > 0 ? (Price / OpenPrice) - 1 : 0;
    }

    /// <summary>What the Live page needs, separate so tests never call Schwab or wait a minute.</summary>
    public interface ILiveBarSource
    {
        /// <summary>The latest bars. Returns <paramref name="previous"/> without asking Schwab when they can't have changed.</summary>
        Task<LiveSession> Load(string symbol, LiveSession? previous, CancellationToken cancellationToken);
        /// <summary>
        /// The whole portfolio. The first time in a session it downloads every holding's bars, about half a second each, reporting how many are
        /// done of how many; after that it only asks for the latest prices. Cancelling keeps what was downloaded for the next time.
        /// </summary>
        Task<LiveSession> LoadPortfolio(Action<int, int>? progress, CancellationToken cancellationToken);
        /// <summary>Waits until a new bar should be ready: a few seconds past the next whole minute.</summary>
        Task WaitForNextBar(CancellationToken cancellationToken);
    }

    /// <summary>
    /// Downloads minute bars from Schwab with the runner's own client. It only reads; nothing is stored. The client is kept between
    /// downloads (it signs in and looks up the market hours first), and replaced each day and after any failure.
    /// </summary>
    public sealed class LiveBarSource : ILiveBarSource, IDisposable
    {
        /// <summary>How long after a minute ends to ask for its bar.</summary>
        internal static readonly TimeSpan Delay = TimeSpan.FromSeconds(5);

        /// <summary>How many unwatched minutes to leave out of the portfolio's chart before downloading every holding's bars again.</summary>
        private const int GAP_MINUTES = 3;
        /// <summary>How long the portfolio's shares and cash are used before reading them again.</summary>
        private static readonly TimeSpan HoldingsAge = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan ClosingTime = TimeSpan.FromMinutes(2);

        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILoggerFactory _loggerFactory;
        private readonly SemaphoreSlim _lock = new(1, 1);
        private Client? _client;
        private PortfolioDay? _day;
        private LiveSession? _portfolio;
        private (long Minute, DateTime DayUtc) _portfolioAsOf;

        private sealed record Client(SchwabService Broker, LocalJobCancellation Cancellation, DateTimeOffset Since) : IDisposable
        {
            public void Dispose() { Cancellation.Cancel(); Broker.Dispose(); }
        }

        public LiveBarSource(IConfiguration configuration, IHostEnvironment environment, IHttpClientFactory httpClientFactory, ILoggerFactory loggerFactory)
        {
            _configuration = configuration;
            _environment = environment;
            _httpClientFactory = httpClientFactory;
            _loggerFactory = loggerFactory;
        }

        internal TimeProvider Clock { get; init; } = TimeProvider.System;
        /// <summary>For tests; null signs in with the saved Schwab token.</summary>
        internal ISchwabAccessTokenService? AccessTokens { get; init; }
        internal Func<IAppCancellation, RateLimiter>? RateLimiters { get; init; }

        public async Task<LiveSession> Load(string symbol, LiveSession? previous, CancellationToken cancellationToken)
        {
            var now = Clock.GetLocalNow().DateTime;
            if (previous != null && previous.Symbol == symbol && previous.NextOpen > now) { return previous; }
            await _lock.WaitAsync(cancellationToken);
            try { return await Ask(broker => LoadStock(broker, symbol, now), cancellationToken); }
            finally { _lock.Release(); }
        }

        private static async Task<LiveSession> LoadStock(SchwabService broker, string symbol, DateTime now)
        {
            var (open, close, nextOpen) = await Session(broker, now);
            return new LiveSession(symbol, open, close, nextOpen, await Bars(broker, symbol, open, close));
        }

        /// <summary>Today's session, or the last one and when the next opens.</summary>
        private static async Task<(DateTime Open, DateTime Close, DateTime? NextOpen)> Session(SchwabService broker, DateTime now)
        {
            var open = await broker.GetMarketOpen();
            if (now >= open) { return (open, await broker.GetMarketClose(), null); }
            var last = await broker.GetLastMarketDay();
            return (last.TradingTimeOpen, last.TradingTimeClose, open);
        }

        private static async Task<LiveBar[]> Bars(SchwabService broker, string symbol, DateTime open, DateTime close)
        {
            var (from, to) = (new DateTimeOffset(open), new DateTimeOffset(close));
            return (await broker.GetMinuteBars(symbol, 1, from, to))
                .Where(b => b.BarTimeMilliseconds >= from.ToUnixTimeMilliseconds() && b.BarTimeMilliseconds < to.ToUnixTimeMilliseconds())
                .Select(b => new LiveBar(b.BarTimeMilliseconds, b.OpenPrice, b.HighPrice, b.LowPrice, b.ClosePrice, b.Volume)).ToArray();
        }

        public async Task<LiveSession> LoadPortfolio(Action<int, int>? progress, CancellationToken cancellationToken)
        {
            await _lock.WaitAsync(cancellationToken);
            try
            {
                var now = Clock.GetLocalNow().DateTime;
                if (_portfolio is LiveSession known && (known.NextOpen is DateTime next ? now < next
                    : _portfolioAsOf == (PortfolioDay.FinishedMinute(now, known.Close), Clock.GetUtcNow().UtcDateTime.Date))) { return known; }
                // The client reads the shares and cash only when it connects, so reconnect now and then, and when nobody was watching (a run may have traded).
                var unwatched = _day?.LastMinute is long last && PortfolioDay.Milliseconds(now) - last > (GAP_MINUTES + 1) * 60_000;
                if (_client != null && (unwatched || Clock.GetUtcNow() - _client.Since > HoldingsAge)) { Discard(); }
                return await Ask(broker => LoadPortfolio(broker, progress, cancellationToken), cancellationToken);
            }
            finally { _lock.Release(); }
        }

        private async Task<LiveSession> LoadPortfolio(SchwabService broker, Action<int, int>? progress, CancellationToken cancellationToken)
        {
            DateTime Now() => Clock.GetLocalNow().DateTime;
            var now = Now();
            var (open, close, nextOpen) = await Session(broker, now);
            var minute = PortfolioDay.FinishedMinute(now, close);
            if (minute < PortfolioDay.Milliseconds(open)) { return new LiveSession(LiveSession.PORTFOLIO, open, close, nextOpen, [], []); }
            if (_day?.Open != open) { _day = new PortfolioDay(open); }
            var day = _day;
            // Quotes go on moving after the close, so once it is a little past, only the bars count.
            bool Closed() => now >= close + ClosingTime;

            var positions = await Positions(broker);
            var cash = (await broker.GetAccount()).Balance.TradableCash;
            // One missed minute or two are left out; more are filled in from the bars.
            var fill = !day.Has(minute) && (day.LastMinute is not long last || Closed() || minute - last > GAP_MINUTES * 60_000);
            var missing = positions.Where(p => day.NeedsBars(p.Symbol, minute, !fill ? int.MaxValue : Closed() ? 0 : GAP_MINUTES)).Select(p => p.Symbol).ToArray();
            for (var i = 0; i < missing.Length; i++)
            {
                progress?.Invoke(i, missing.Length);
                cancellationToken.ThrowIfCancellationRequested();
                var asOf = PortfolioDay.FinishedMinute(Now(), close);
                LiveBar[] bars;
                try { bars = await Bars(broker, missing[i], open, close); }
                // Not a stock Schwab has bars for: it counts at its quoted price.
                catch (HttpRequestException e) when (e.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound) { bars = []; }
                day.SetBars(missing[i], asOf, bars);
            }
            if (fill) { day.Fill(positions, cash); }
            now = Now();
            if (!Closed())
            {
                if (missing.Length > 0) { positions = await Positions(broker); }
                minute = PortfolioDay.FinishedMinute(now, close);
                day.SetLatest(minute, positions, cash);
            }
            _portfolio = day.Session(close, nextOpen, positions, cash, useQuotes: !Closed());
            _portfolioAsOf = (minute, Clock.GetUtcNow().UtcDateTime.Date);
            return _portfolio;
        }

        private static async Task<Position[]> Positions(SchwabService broker) =>
            (await broker.GetPositions() ?? throw new InvalidOperationException("Schwab's list of holdings is incomplete.")).Where(p => p.Quantity > 0).ToArray();

        /// <summary>Asks Schwab with the current client, or a new one when there is none or the day has changed.</summary>
        private async Task<LiveSession> Ask(Func<SchwabService, Task<LiveSession>> question, CancellationToken cancellationToken)
        {
            try
            {
                // The client only knows the market hours around the (UTC) day it started on.
                if (_client != null && _client.Since.UtcDateTime.Date != Clock.GetUtcNow().UtcDateTime.Date) { Discard(); }
                _client ??= Connect();
                return await question(_client.Broker);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested && _client?.Cancellation.IsCancellationRequested == false) { throw; }
            catch (Exception e)
            {
                var signedOut = e is OperationCanceledException && _client?.Cancellation.IsCancellationRequested == true;
                Discard();
                if (signedOut) { throw new InvalidOperationException("Schwab sign-in failed. Check it on the Run page.", e); }
                throw;
            }
        }

        public Task WaitForNextBar(CancellationToken cancellationToken) => Task.Delay(UntilNextBar(Clock.GetUtcNow()), Clock, cancellationToken);

        internal static TimeSpan UntilNextBar(DateTimeOffset now)
        {
            var sinceMinute = TimeSpan.FromTicks(now.UtcTicks % TimeSpan.TicksPerMinute);
            return (sinceMinute < Delay ? TimeSpan.Zero : TimeSpan.FromMinutes(1)) + Delay - sinceMinute;
        }

        private Client Connect()
        {
            // Ended by the client itself when it can't sign in.
            var cancellation = new LocalJobCancellation(CancellationToken.None);
            var rateLimiter = RateLimiters?.Invoke(cancellation) ?? new RateLimiter(cancellation, _environment);
            var tokens = AccessTokens ?? new SchwabAccessTokenService(_configuration, cancellation, _loggerFactory.CreateLogger<SchwabAccessTokenService>());
            return new Client(new SchwabService(tokens, _loggerFactory.CreateLogger<SchwabService>(), cancellation, rateLimiter, _httpClientFactory, _configuration),
                cancellation, Clock.GetUtcNow());
        }

        private void Discard()
        {
            _client?.Dispose();
            _client = null;
        }

        public void Dispose() => Discard();
    }
}
