using Bunit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NGUInterface.Components.Pages;
using NGUInterface.Services;
using NumbersGoUp.Local;
using NumbersGoUp.Utils;
using NumbersGoUpBase.Utils;
using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Threading.Channels;

namespace NGUInterface.Tests
{
    /// <summary>The live feed's downloads, with Schwab's answers faked at the network.</summary>
    public sealed class LiveBarSourceTests : IDisposable
    {
        private sealed class FakeSchwab : HttpMessageHandler, IHttpClientFactory, ISchwabAccessTokenService, IHostEnvironment
        {
            public ConcurrentQueue<Uri> Requests { get; } = new();
            public Uri[] BarRequests => Requests.Where(r => r.AbsolutePath.EndsWith("/pricehistory")).ToArray();
            /// <summary>The market opens on every day, this long after now (each day at the same time).</summary>
            public TimeSpan OpensIn { get; set; } = TimeSpan.FromHours(-1);
            public string? Token { get; set; } = "token";
            public HttpStatusCode BarStatus { get; set; } = HttpStatusCode.OK;
            public Func<long, long, IEnumerable<(long Time, double Close)>> Bars { get; set; } = (_, _) => [];

            public Action<Uri>? OnRequest { get; set; }
            public Dictionary<string, HttpStatusCode> BarStatusOf { get; } = new();
            /// <summary>Bars of a stock, instead of <see cref="Bars"/>.</summary>
            public Dictionary<string, Func<long, IEnumerable<(long Time, double Close)>>> BarsOf { get; } = new();
            public Dictionary<string, double> Shares { get; } = new();
            public Dictionary<string, double> Quotes { get; } = new();
            public double Cash { get; set; } = 1_000;

            public HttpClient CreateClient(string name) => new(this, disposeHandler: false);
            public Task<string> GetAccessToken() => Task.FromResult(Token!);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Requests.Enqueue(request.RequestUri!);
                OnRequest?.Invoke(request.RequestUri!);
                var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
                var path = request.RequestUri.AbsolutePath;
                if (path.EndsWith("/pricehistory"))
                {
                    var from = long.Parse(query["startDate"]!);
                    var bars = (BarsOf.TryGetValue(query["symbol"]!, out var own) ? own(from) : Bars(from, long.Parse(query["endDate"]!))).Select(b => FormattableString.Invariant($$"""{"open":{{b.Close - 1}},"high":{{b.Close + 1}},"low":{{b.Close - 2}},"close":{{b.Close}},"volume":500,"datetime":{{b.Time}}}"""));
                    return Json($$"""{"candles":[{{string.Join(",", bars)}}],"empty":false}""", BarStatusOf.GetValueOrDefault(query["symbol"]!, BarStatus));
                }
                if (path.EndsWith("/markets/equity"))
                {
                    var open = Start + OpensIn + (DateTime.Parse(query["date"]!) - Start.UtcDateTime.Date);
                    return Json("{\"equity\":{\"EQ\":{\"isOpen\":true,\"sessionHours\":{\"regularMarket\":[{\"start\":\"" + open.ToString("yyyy-MM-ddTHH:mm:sszzz") + "\",\"end\":\"" + open.AddHours(6.5).ToString("yyyy-MM-ddTHH:mm:sszzz") + "\"}]}}}}");
                }
                if (path.EndsWith("/accountNumbers")) { return Json("""[{"accountNumber":"1","hashValue":"HASH"}]"""); }
                if (path.EndsWith("/quotes"))
                {
                    return Json("{" + string.Join(",", query["symbols"]!.Split(',').Where(Quotes.ContainsKey).Select(s => FormattableString.Invariant($"\"{s}\":{{\"quote\":{{\"lastPrice\":{Quotes[s]},\"tradeTime\":1}}}}"))) + "}");
                }
                var positions = Shares.Select(s => FormattableString.Invariant($"{{\"averagePrice\":1,\"longQuantity\":{s.Value},\"marketValue\":{s.Value * 7},\"instrument\":{{\"symbol\":\"{s.Key}\"}}}}"));
                return Json("{\"securitiesAccount\":{\"accountNumber\":\"1\",\"positions\":[" + string.Join(",", positions) + "],\"currentBalances\":{\"cashBalance\":" + FormattableString.Invariant($"{Cash}") + "}}}");
            }
            private static Task<HttpResponseMessage> Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
                Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

            public string EnvironmentName { get; set; } = "Production";
            public string ApplicationName { get; set; } = "";
            public string ContentRootPath { get; set; } = "";
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }

        // Whole seconds, as Schwab's times are.
        private static readonly DateTimeOffset Start = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        /// <summary>Stands still until a test moves it, so no minute ends halfway.</summary>
        private sealed class MovedClock : TimeProvider
        {
            public TimeSpan By { get; set; }
            public override DateTimeOffset GetUtcNow() => Start + By;
        }

        private readonly MovedClock _clock = new();
        private readonly FakeSchwab _schwab = new();
        private readonly LiveBarSource _source;

        public LiveBarSourceTests()
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["SchwabAccountNumber"] = "1" }).Build();
            _source = new LiveBarSource(config, _schwab, _schwab, NullLoggerFactory.Instance)
            {
                Clock = _clock,
                AccessTokens = _schwab,
                RateLimiters = cancellation => new RateLimiter(cancellation, _schwab) { SchwabIntervalMilliseconds = 0 }
            };
        }
        public void Dispose() => _source.Dispose();

        [Fact]
        public async Task WhileTheMarketIsOpen_EveryLoadDownloadsTodaysMinutes()
        {
            var minutes = 1;
            _schwab.Bars = (from, to) => Enumerable.Range(-1, minutes + 1).Select(i => (from + (i * 60_000L), 100.0 + i)).Append((to, 1)); // one before the open and one after the close

            var first = await _source.Load("MSFT", null, CancellationToken.None);
            minutes = 2;
            var second = await _source.Load("MSFT", first, CancellationToken.None);

            var open = Start.AddHours(-1);
            Assert.Equal((open.LocalDateTime, open.AddHours(6.5).LocalDateTime, null), (first.Open, first.Close, first.NextOpen));
            Assert.Equal(new LiveBar(open.ToUnixTimeMilliseconds(), 99, 101, 98, 100, 500), Assert.Single(first.Bars));
            Assert.Equal(new[] { 100.0, 101.0 }, second.Bars.Select(b => b.Close));
            Assert.All(_schwab.BarRequests, r => Assert.Contains("symbol=MSFT&periodType=day&frequencyType=minute&frequency=1&", r.Query));
            // Signed in and looked up the market hours once.
            Assert.Single(_schwab.Requests, r => r.AbsolutePath.EndsWith("/accountNumbers"));
        }

        [Fact]
        public async Task BeforeTheOpen_TheLastSessionIsDownloadedOnce()
        {
            _schwab.OpensIn = TimeSpan.FromHours(2);
            _schwab.Bars = (from, _) => [(from, 50)];

            var session = await _source.Load("MSFT", null, CancellationToken.None);
            var again = await _source.Load("MSFT", session, CancellationToken.None);

            Assert.Equal((Start.AddHours(2).AddDays(-1).LocalDateTime, Start.AddHours(2).LocalDateTime), (session.Open, session.NextOpen));
            Assert.Single(session.Bars);
            Assert.Same(session, again);
            Assert.Single(_schwab.BarRequests);

            // Another stock's session is no use, and neither is this one after the next open.
            Assert.Equal("AAPL", (await _source.Load("AAPL", session, CancellationToken.None)).Symbol);
            Assert.NotSame(session, await _source.Load("MSFT", session with { NextOpen = Start.AddSeconds(-1).LocalDateTime }, CancellationToken.None));
            Assert.Equal(3, _schwab.BarRequests.Length);
        }

        [Fact]
        public async Task AFailedSignIn_IsExplained_AndTriedAgain()
        {
            _schwab.Token = null;
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _source.Load("MSFT", null, CancellationToken.None));
            Assert.Equal("Schwab sign-in failed. Check it on the Run page.", error.Message);

            _schwab.Token = "token";
            Assert.Equal("MSFT", (await _source.Load("MSFT", null, CancellationToken.None)).Symbol);
        }

        [Fact]
        public async Task AFailedDownload_IsTriedAgainWithANewSignIn()
        {
            _schwab.BarStatus = HttpStatusCode.Unauthorized;
            await Assert.ThrowsAsync<HttpRequestException>(() => _source.Load("MSFT", null, CancellationToken.None));

            _schwab.BarStatus = HttpStatusCode.OK;
            await _source.Load("MSFT", null, CancellationToken.None);

            Assert.Equal(2, _schwab.Requests.Count(r => r.AbsolutePath.EndsWith("/accountNumbers")));
        }

        /// <summary>One bar a minute from the open.</summary>
        private static Func<long, IEnumerable<(long, double)>> Every(params double[] closes) => from => closes.Select((c, i) => (from + (i * 60_000L), c));
        private Task<LiveSession> Portfolio() => _source.LoadPortfolio(null, CancellationToken.None);
        private int Connections => _schwab.Requests.Count(r => r.AbsolutePath.EndsWith("/accountNumbers"));

        [Fact]
        public async Task ThePortfolio_IsAllHoldingsAndCash_PerMinute()
        {
            (_schwab.Shares["AAA"], _schwab.Shares["BBB"]) = (10, 2);
            (_schwab.Quotes["AAA"], _schwab.Quotes["BBB"]) = (13, 60);
            _schwab.BarsOf["AAA"] = Every(11, 12, 12);
            _schwab.BarsOf["BBB"] = from => [(from + 60_000, 50)]; // first traded in the second minute, at 49
            var progress = new List<(int, int)>();

            var session = await _source.LoadPortfolio((done, of) => progress.Add((done, of)), CancellationToken.None);

            var open = Start.AddHours(-1).ToUnixTimeMilliseconds();
            Assert.Equal(new[] { 1_000 + 110 + 98, 1_000 + 120 + 100, 1_000 + 120 + 100, 1_000 + 130 + 120.0 }, session.Bars.Select(b => b.Close));
            Assert.Equal(new[] { open, open + 60_000, open + 120_000 }, session.Bars.Take(3).Select(b => b.Time));
            Assert.InRange(session.Bars[3].Time, Start.AddMinutes(-3).ToUnixTimeMilliseconds(), Start.AddMinutes(-1).ToUnixTimeMilliseconds()); // the minute that just finished
            Assert.Equal(1_000 + 100 + 98, session.Bars[0].Open); // everything at its opening price
            Assert.Equal(new[] { new LiveHolding("AAA", 10, 10, 13, 130 / 1_250.0), new LiveHolding("BBB", 2, 49, 60, 120 / 1_250.0) }, session.Holdings);
            Assert.Equal((30, 0.3), (session.Holdings![0].Change, Math.Round(session.Holdings[0].ChangeShare, 9)));
            Assert.Equal(new[] { (0, 2), (1, 2) }, progress);
        }

        [Fact]
        public async Task AfterTheFirstTime_AMinuteOfThePortfolio_TakesOneRequest()
        {
            _schwab.Shares["AAA"] = 10;
            _schwab.Quotes["AAA"] = 13;
            _schwab.BarsOf["AAA"] = Every(11);
            var first = await Portfolio();
            var requests = _schwab.Requests.Count;

            Assert.Same(first, await Portfolio()); // the same minute, e.g. from another window
            Assert.Equal(requests, _schwab.Requests.Count);

            _clock.By = TimeSpan.FromMinutes(1);
            _schwab.Quotes["AAA"] = 14;
            var second = await Portfolio();

            Assert.EndsWith("/quotes", Assert.Single(_schwab.Requests.Skip(requests)).AbsolutePath);
            Assert.Equal(first.Bars.Length + 1, second.Bars.Length);
            Assert.Equal((1_130.0, 1_140.0), (second.Bars[^1].Open, second.Bars[^1].Close));
        }

        [Fact]
        public async Task MinutesNobodyWatched_AreFilledIn_WithoutChangingTheKnownOnes()
        {
            _schwab.Shares["AAA"] = 10;
            _schwab.Quotes["AAA"] = 13;
            _schwab.BarsOf["AAA"] = Every(11);
            var first = await Portfolio();

            // A run bought more in between.
            _clock.By = TimeSpan.FromMinutes(8);
            (_schwab.Shares["AAA"], _schwab.Shares["NEW"], _schwab.Cash) = (20, 1, 800);
            _schwab.Quotes["NEW"] = 70;
            _schwab.BarsOf["AAA"] = from => [(from, 99), (first.Bars[^1].Time + 120_000, 15)];
            _schwab.BarsOf["NEW"] = Every(70);
            var second = await Portfolio();

            Assert.Equal(first.Bars, second.Bars.Take(first.Bars.Length));
            Assert.Equal(new[] { 800 + 300 + 70, 800 + 260 + 70.0 }, second.Bars.Skip(first.Bars.Length).Select(b => b.Close));
            Assert.Equal(2, Connections);
        }

        [Fact]
        public async Task SharesAndCash_AreReadAgain_EveryTenMinutes()
        {
            _schwab.Shares["AAA"] = 10;
            _schwab.Quotes["AAA"] = 13;
            for (var minute = 0; minute <= 12; minute += 2)
            {
                _clock.By = TimeSpan.FromMinutes(minute);
                await Portfolio();
            }
            Assert.Equal(2, Connections);
            Assert.Single(_schwab.BarRequests);
        }

        [Fact]
        public async Task BeforeTheOpen_ThePortfolioIsTheLastSessions_AtItsClosingPrices()
        {
            _schwab.OpensIn = TimeSpan.FromHours(2);
            _schwab.Shares["AAA"] = 10;
            _schwab.Quotes["AAA"] = 99; // traded since the close
            _schwab.BarsOf["AAA"] = Every(11, 12);

            var session = await Portfolio();
            var requests = _schwab.Requests.Count;

            Assert.Equal(Start.AddHours(2).LocalDateTime, session.NextOpen);
            Assert.Equal(new[] { 1_110.0, 1_120.0 }, session.Bars.Select(b => b.Close));
            Assert.Equal(12, Assert.Single(session.Holdings!).Price);
            _clock.By = TimeSpan.FromMinutes(5);
            Assert.Same(session, await Portfolio());
            Assert.Equal(requests, _schwab.Requests.Count);
        }

        [Fact]
        public async Task InTheFirstMinute_ThereIsNoPortfolioValueYet()
        {
            _schwab.OpensIn = TimeSpan.FromSeconds(-1);
            _schwab.Shares["AAA"] = 10;

            Assert.Empty((await Portfolio()).Bars);
            Assert.Empty(_schwab.BarRequests);
        }

        [Fact]
        public async Task AHoldingWithoutBars_CountsAtItsLatestPrice()
        {
            (_schwab.Shares["AAA"], _schwab.Shares["FUND"], _schwab.Shares["ODD"]) = (10, 3, 2);
            (_schwab.Quotes["AAA"], _schwab.Quotes["FUND"]) = (13, 5); // no quote for ODD: Schwab's own value, 7 a share
            _schwab.BarsOf["AAA"] = Every(11);
            _schwab.BarStatusOf["FUND"] = HttpStatusCode.NotFound;

            Assert.Equal(new[] { 1_000 + 110 + 15 + 14, 1_000 + 130 + 15 + 14.0 }, (await Portfolio()).Bars.Select(b => b.Close));
        }

        [Fact]
        public async Task AnInterruptedPortfolioDownload_GoesOnWhereItWas()
        {
            foreach (var symbol in new[] { "AAA", "BBB", "CCC" }) { (_schwab.Shares[symbol], _schwab.Quotes[symbol]) = (1, 5); }
            using var stop = new CancellationTokenSource();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _source.LoadPortfolio((done, _) => { if (done == 1) { stop.Cancel(); } }, stop.Token));

            // Then Schwab fails on the last one.
            _schwab.BarStatusOf["CCC"] = HttpStatusCode.InternalServerError;
            await Assert.ThrowsAsync<HttpRequestException>(Portfolio);
            _schwab.BarStatusOf.Clear();
            await Portfolio();

            Assert.Equal(new[] { "AAA", "BBB", "CCC", "CCC" }, _schwab.BarRequests.Select(r => System.Web.HttpUtility.ParseQueryString(r.Query)["symbol"]));
        }

        [Theory]
        [InlineData(0, 5)]
        [InlineData(4, 1)]
        [InlineData(5, 60)]
        [InlineData(6, 59)]
        [InlineData(59, 6)]
        public void TheNextBar_IsFiveSecondsPastTheMinute(int second, int wait) =>
            Assert.Equal(TimeSpan.FromSeconds(wait), LiveBarSource.UntilNextBar(new DateTimeOffset(2026, 12, 28, 6, 31, second, TimeSpan.FromHours(-8))));
    }

    /// <summary>The Live page over a fake feed whose minutes pass when a test says so.</summary>
    public sealed class LivePageTests : BunitContext
    {
        private sealed class FakeFeed : ILiveBarSource
        {
            private readonly Channel<bool> _minutes = Channel.CreateUnbounded<bool>();
            public ConcurrentQueue<string> Loads { get; } = new();
            public Func<string, LiveSession> Answer { get; set; } = symbol => Session(symbol, 100);
            public int Following;
            public Task<LiveSession> Load(string symbol, LiveSession? previous, CancellationToken cancellationToken)
            {
                Loads.Enqueue(symbol);
                try { return Task.FromResult(Answer(symbol)); } catch (Exception e) { return Task.FromException<LiveSession>(e); }
            }
            /// <summary>Ends the portfolio's download.</summary>
            public TaskCompletionSource<LiveSession> Portfolio { get; set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public Action<int, int>? Progress { get; private set; }
            public Task<LiveSession> LoadPortfolio(Action<int, int>? progress, CancellationToken cancellationToken)
            {
                Loads.Enqueue(LiveSession.PORTFOLIO);
                Progress = progress;
                return Portfolio.Task.WaitAsync(cancellationToken);
            }
            public async Task WaitForNextBar(CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref Following);
                try { await _minutes.Reader.ReadAsync(cancellationToken); } finally { Interlocked.Decrement(ref Following); }
            }
            public void MinutePasses() => _minutes.Writer.TryWrite(true);
        }
        private sealed class NoRunner : IJobRunner
        {
            public bool TradingEnabled => false;
            public Task<RunOutcome> Run(string runType, CancellationToken cancellationToken) => throw new NotSupportedException();
        }
        private sealed class ProcessCheck : IRunnerProcessCheck
        {
            public bool Running { get; set; }
            public bool IsRunning() => Running;
        }

        private static LiveSession Session(string symbol, params double[] closes)
        {
            var open = DateTime.Now.AddHours(-1);
            return new LiveSession(symbol, open, DateTime.Now.AddHours(5), null,
                closes.Select((c, i) => new LiveBar(new DateTimeOffset(open).AddMinutes(i).ToUnixTimeMilliseconds(), closes[0], c + 1, c - 1, c, 1_000)).ToArray());
        }

        private readonly ChartDatabase _db = new();
        private readonly FakeFeed _feed = new();
        private readonly ProcessCheck _process = new();
        private readonly BunitJSModuleInterop _chart;

        public LivePageTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
            _chart = JSInterop.SetupModule("./js/livechart.js");
            _chart.Mode = JSRuntimeMode.Loose;
            Services.AddSingleton(new StockChartReader(_db.Config));
            Services.AddSingleton<ILiveBarSource>(_feed);
            Services.AddSingleton(new RunManager(new NoRunner(), _process, Options.Create(new NguiOptions()), NullLogger<RunManager>.Instance));
            _db.Add("AAPL", 5);
            _db.Add("MSFT", 5);
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _db.Dispose();
        }

        private static string Status(IRenderedComponent<Live> page) => page.Find(".feed-status").TextContent;
        private static string LastPrice(IRenderedComponent<Live> page) => page.Find(".live-figures strong").TextContent;

        [Fact]
        public void EveryMinute_TheChartAndFiguresAreUpdated()
        {
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));
            Assert.StartsWith("Live, every minute.", Status(page));

            _feed.Answer = symbol => Session(symbol, 100, 98.5);
            _feed.MinutePasses();

            page.WaitForAssertion(() => Assert.Equal("98.50", LastPrice(page)));
            Assert.Equal(new[] { "98.50", "−1.50", "101.00", "97.50", "2,000" }, page.FindAll(".live-figures strong").Select(f => f.TextContent));
            Assert.Equal("−1.50%", page.FindAll(".live-figures small")[1].TextContent);
            Assert.Equal(2, page.FindAll(".table-view tbody tr").Count);
            page.WaitForAssertion(() => _chart.VerifyInvoke("render", 2));
            Assert.Equal(new[] { "MSFT", "MSFT" }, _feed.Loads);
        }

        [Fact]
        public void ChoosingAnotherStock_FollowsOnlyThatOne()
        {
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));

            _feed.Answer = symbol => Session(symbol, symbol == "AAPL" ? 200 : 100);
            page.Find("select[aria-label=Stock]").Change("AAPL");
            page.WaitForAssertion(() => Assert.Equal("200.00", LastPrice(page)));
            page.WaitForAssertion(() => Assert.Equal(1, _feed.Following));

            _feed.MinutePasses();
            page.WaitForAssertion(() => Assert.Equal(new[] { "MSFT", "AAPL", "AAPL" }, _feed.Loads));
        }

        [Fact]
        public void WhileARunIsInProgress_NothingIsDownloaded()
        {
            _process.Running = true;
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.StartsWith("Paused while a run is in progress", Status(page)));
            Assert.Empty(_feed.Loads);

            _process.Running = false;
            _feed.MinutePasses();
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));
        }

        [Fact]
        public void AFailedUpdate_KeepsTheChart_AndTriesAgain()
        {
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));

            _feed.Answer = _ => throw new HttpRequestException("Schwab is down.");
            _feed.MinutePasses();
            page.WaitForAssertion(() => Assert.Contains("Couldn't load MSFT: Schwab is down.", page.Find(".notice").TextContent));
            Assert.Equal("100.00", LastPrice(page));

            _feed.Answer = symbol => Session(symbol, 100, 103);
            _feed.MinutePasses();
            page.WaitForAssertion(() => Assert.Equal("103.00", LastPrice(page)));
            Assert.Empty(page.FindAll(".notice"));
        }

        [Fact]
        public void AFailureForANewStock_DoesNotLeaveTheOldOnesPrices()
        {
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));

            _feed.Answer = _ => throw new HttpRequestException("Schwab is down.");
            page.Find("select[aria-label=Stock]").Change("AAPL");

            page.WaitForAssertion(() => Assert.Contains("Couldn't load AAPL", page.Find(".notice").TextContent));
            Assert.Empty(page.FindAll(".live-figures"));
        }

        [Fact]
        public void WithTheMarketClosed_ItSaysWhichDayThisIs_AndWhenItsLiveAgain()
        {
            _feed.Answer = symbol => Session(symbol, 100) with { Open = new DateTime(2026, 12, 24, 6, 30, 0), Close = new DateTime(2026, 12, 24, 10, 0, 0), NextOpen = new DateTime(2026, 12, 28, 6, 30, 0) };

            var page = Render<Live>();

            page.WaitForAssertion(() => Assert.Equal("Market closed. Showing Thursday, December 24; live again Monday, December 28 at 6:30 AM.", Status(page).Replace('\u202f', ' ')));
            Assert.Equal("Close", page.Find(".live-figures span").TextContent);
        }

        private static LiveSession PortfolioSession(params double[] values) => Session(LiveSession.PORTFOLIO, values) with
        {
            Holdings = [new("AAPL", 10, 100, 103, 0.5), new("MSFT", 5, 200, 190, 0.25), new("NVDA", 1, 50, 50, 0.1)]
        };

        [Fact]
        public async Task FullPortfolio_ReplacesTheStock_AndItsSelector()
        {
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));
            Assert.False(page.Find("select[aria-label=Stock]").HasAttribute("disabled"));

            page.Find("input[role=switch]").Change(true);

            Assert.True(page.Find("select[aria-label=Stock]").HasAttribute("disabled"));
            Assert.Empty(page.FindAll(".live-figures")); // not the stock's, while the portfolio loads
            page.WaitForAssertion(() => Assert.NotNull(_feed.Progress));
            await page.InvokeAsync(() => _feed.Progress!(12, 100));
            Assert.Equal("Loading the day's prices of each holding: 12 of 100…", Status(page));

            _feed.Portfolio.SetResult(PortfolioSession(50_000, 49_980));

            page.WaitForAssertion(() => Assert.Equal(new[] { "49,980.00", "−20.00", "50,001.00", "49,979.00", "3" }, page.FindAll(".live-figures strong").Select(f => f.TextContent)));
            Assert.Equal("1 up, 1 down", page.FindAll(".live-figures small")[2].TextContent);
            Assert.Equal(new[] { "AAPL", "NVDA", "MSFT" }, page.FindAll(".holdings tbody tr").Select(r => r.Children[0].TextContent)); // largest gain first
            Assert.Equal(new[] { "MSFT", "−50.00", "−5.00%", "190.00", "5", "950.00", "25.00%" }, page.FindAll(".holdings tbody tr")[2].Children.Select(c => c.TextContent));
            Assert.True(page.FindAll(".chart-card")[1].HasAttribute("hidden")); // no volume

            _feed.Portfolio = new();
            _feed.Portfolio.SetResult(PortfolioSession(50_000, 49_980, 50_010));
            _feed.MinutePasses();
            page.WaitForAssertion(() => Assert.Equal("50,010.00", LastPrice(page)));

            page.Find("input[role=switch]").Change(false);
            page.WaitForAssertion(() => Assert.Equal("100.00", LastPrice(page)));
            Assert.Empty(page.FindAll(".holdings"));
            Assert.False(page.Find("select[aria-label=Stock]").HasAttribute("disabled"));
            Assert.Equal(new[] { "MSFT", LiveSession.PORTFOLIO, LiveSession.PORTFOLIO, "MSFT" }, _feed.Loads);
        }

        [Fact]
        public async Task ARunStarting_StopsThePortfoliosDownload()
        {
            var page = Render<Live>();
            page.Find("input[role=switch]").Change(true);
            page.WaitForAssertion(() => Assert.NotNull(_feed.Progress));

            _process.Running = true;
            await page.InvokeAsync(() => _feed.Progress!(5, 100));

            page.WaitForAssertion(() => Assert.StartsWith("Paused while a run is in progress", Status(page)));
            page.WaitForAssertion(() => Assert.Equal(1, _feed.Following));
            Assert.Empty(page.FindAll(".notice"));

            _process.Running = false;
            _feed.Portfolio.SetResult(PortfolioSession(50_000));
            _feed.MinutePasses();
            page.WaitForAssertion(() => Assert.Equal("50,000.00", LastPrice(page)));
        }

        [Fact]
        public async Task LeavingThePage_StopsTheFeed()
        {
            var page = Render<Live>();
            page.WaitForAssertion(() => Assert.Equal(1, _feed.Following));

            await DisposeComponentsAsync();

            Assert.True(SpinWait.SpinUntil(() => _feed.Following == 0, TestTimeouts.Render));
        }
    }
}
