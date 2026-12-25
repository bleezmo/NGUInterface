using NumbersGoUp.Models;

namespace NGUInterface.Services
{
    /// <summary>
    /// The portfolio's value per minute in one session, and the holdings' own bars it was worked out from. A minute's value stays as it was
    /// once known, so trades later in the day don't change it; the minutes nobody was watching are filled in with the holdings of the moment.
    /// </summary>
    internal sealed class PortfolioDay(DateTime open)
    {
        private const long MINUTE = 60_000;

        private readonly Dictionary<string, (long AsOf, LiveBar[] Bars)> _bars = new();
        private readonly SortedDictionary<long, double> _values = new();
        /// <summary>The value at the opening prices.</summary>
        private double? _start;

        public DateTime Open { get; } = open;
        public long? LastMinute => _values.Count == 0 ? null : _values.Keys.Last();
        public bool Has(long minute) => _values.ContainsKey(minute);

        /// <summary>The last finished minute of the session at a time, as the start of its bar. Before the open until the first has finished.</summary>
        public static long FinishedMinute(DateTime now, DateTime close)
        {
            var milliseconds = Math.Min(Milliseconds(now), Milliseconds(close));
            return milliseconds - (milliseconds % MINUTE) - MINUTE;
        }

        public static long Milliseconds(DateTime time) => new DateTimeOffset(time).ToUnixTimeMilliseconds();

        /// <summary>Whether a holding's bars have to be downloaded: when there are none yet, or they end too long before <paramref name="minute"/>.</summary>
        public bool NeedsBars(string symbol, long minute, int minutesMissing) =>
            !_bars.TryGetValue(symbol, out var known) || minute - known.AsOf > minutesMissing * MINUTE;

        public void SetBars(string symbol, long asOf, LiveBar[] bars) => _bars[symbol] = (asOf, bars);

        /// <summary>Works out the minutes that aren't known yet from the holdings' bars.</summary>
        public void Fill(IReadOnlyList<Position> positions, double cash)
        {
            if (positions.Count == 0) { return; }
            var asOf = positions.Min(p => _bars[p.Symbol].AsOf);
            var minutes = positions.SelectMany(p => _bars[p.Symbol].Bars).Select(b => b.Time).Where(t => t <= asOf).Distinct().Order().ToArray();
            var totals = Enumerable.Repeat(cash, minutes.Length).ToArray();
            foreach (var position in positions)
            {
                var bars = _bars[position.Symbol].Bars;
                // A stock that didn't trade in a minute keeps its last price; before its first trade it has that one's.
                var price = OpenPrice(position);
                for (int m = 0, b = 0; m < minutes.Length; m++)
                {
                    while (b < bars.Length && bars[b].Time <= minutes[m]) { price = bars[b++].Close; }
                    totals[m] += position.Quantity * price;
                }
            }
            _start ??= cash + positions.Sum(p => p.Quantity * OpenPrice(p));
            for (var m = 0; m < minutes.Length; m++) { _values.TryAdd(minutes[m], totals[m]); }
        }

        /// <summary>Sets a minute's value from the latest quotes.</summary>
        public void SetLatest(long minute, IReadOnlyList<Position> positions, double cash) => _values[minute] = cash + positions.Sum(p => p.Quantity * Quoted(p));

        /// <param name="useQuotes">Prices from the latest quotes instead of the last bars; quotes also move after the close.</param>
        public LiveSession Session(DateTime close, DateTime? nextOpen, IReadOnlyList<Position> positions, double cash, bool useQuotes)
        {
            var bars = new List<LiveBar>(_values.Count);
            foreach (var (minute, value) in _values)
            {
                var before = bars.Count == 0 ? _start ?? value : bars[^1].Close;
                bars.Add(new LiveBar(minute, before, Math.Max(before, value), Math.Min(before, value), value, 0));
            }
            double Price(Position p) => !useQuotes && _bars[p.Symbol].Bars is { Length: > 0 } own ? own[^1].Close : Quoted(p);
            var total = cash + positions.Sum(p => p.Quantity * Price(p));
            var holdings = positions.Select(p => new LiveHolding(p.Symbol, p.Quantity, OpenPrice(p), Price(p), total > 0 ? p.Quantity * Price(p) / total : 0)).ToArray();
            return new LiveSession(LiveSession.PORTFOLIO, Open, close, nextOpen, bars.ToArray(), holdings);
        }

        private double OpenPrice(Position p) => _bars[p.Symbol].Bars is { Length: > 0 } bars ? bars[0].Open : Quoted(p);
        private static double Quoted(Position p) => p.AssetCurrentPrice ?? p.MarketValue / p.Quantity ?? throw new InvalidOperationException($"Schwab has no price for {p.Symbol}.");
    }
}
