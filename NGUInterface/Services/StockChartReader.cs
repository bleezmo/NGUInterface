using Microsoft.EntityFrameworkCore;
using NumbersGoUp.Local;
using NumbersGoUp.Utils;

namespace NGUInterface.Services
{
    /// <summary>
    /// Everything the Charts page draws for one stock, one entry per trading day, oldest first. Values are null where they
    /// can't be computed yet: AlmaSMA needs 120 days of prices, the fit and spectrum 120 days of AlmaSMA.
    /// </summary>
    public sealed record StockChartData(
        string Symbol,
        string[] Dates,
        double[] Close,
        double?[] AlmaSma,
        double?[] Fitted,
        double?[][] Coefficients,   // L0..L4, each one value per day
        double?[] RSquared,
        double[] Periods,           // cycle lengths of the spectrum rows: 120, 60, 40, … 2
        double[]?[] Spectrum,       // per day: amplitude at each period, or null
        // The three strongest cycles (AlmaSmaFits Cycle1..3), strongest first: three arrays each, one value per day.
        // Position: where the day is in the cycle, 0 to 1 (0 = peak, 0.25 = falling, 0.5 = trough, 0.75 = rising).
        double?[][] CyclePeriods,
        double?[][] CycleAmplitudes,
        double?[][] CyclePositions,
        // Option spreads (OptionSpreads table): the at-the-money call and put spread % on each day with a snapshot, and
        // the latest snapshot by strike. Null when the database has no OptionSpreads table yet.
        double?[]? AtmCallSpreadPercent = null,
        double?[]? AtmPutSpreadPercent = null,
        OptionSnapshot? LatestOptions = null,
        bool OptionsCollected = false);

    /// <summary>A day's option quotes for one stock: one expiration, the 10 strikes around the stock price.</summary>
    public sealed record OptionSnapshot(string Date, string Expiration, int DaysToExpiration, double UnderlyingPrice, OptionStrikeQuotes[] Strikes);

    public sealed record OptionStrikeQuotes(double Strike, OptionQuote? Call, OptionQuote? Put);

    public sealed record OptionQuote(double Bid, double Ask, double Spread, double? SpreadPercent, long OpenInterest, long Volume);

    /// <summary>
    /// Reads a stock's prices and AlmaSMA from the shared database (read-only) and computes the Legendre fit and Fourier
    /// spectrum with the same code the runner uses for the AlmaSmaFits table.
    /// </summary>
    public sealed class StockChartReader
    {
        private readonly string _connectionString;

        public StockChartReader(IConfiguration configuration) => _connectionString = SqliteDatabase.GetConnectionString(configuration);

        private SqliteStocksContext Open()
        {
            var options = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(options, _connectionString);
            return new SqliteStocksContext(options.Options);
        }

        /// <summary>The stocks on the ticker list, alphabetically.</summary>
        public async Task<IReadOnlyList<string>> Symbols(CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            return await context.Tickers.Select(t => t.Symbol).OrderBy(s => s).ToListAsync(cancellationToken);
        }

        /// <param name="from">First day to include; earlier history is still read so fits at the start are complete.</param>
        public async Task<StockChartData?> Load(string symbol, DateTime? from, CancellationToken cancellationToken = default)
        {
            await using var context = Open();
            var bars = await context.HistoryBars.AsNoTracking().Where(b => b.Symbol == symbol).OrderBy(b => b.BarDayMilliseconds)
                .Select(b => new { b.Id, b.BarDay, b.ClosePrice }).ToListAsync(cancellationToken);
            if (bars.Count == 0) { return null; }
            var metrics = await context.BarMetrics.AsNoTracking().Where(m => m.Symbol == symbol)
                .Select(m => new { m.HistoryBarId, m.AlmaSMA }).ToListAsync(cancellationToken);
            var almaByBar = metrics.ToDictionary(m => m.HistoryBarId, m => m.AlmaSMA);

            var n = bars.Count;
            var alma = bars.Select(b => almaByBar.TryGetValue(b.Id, out var v) ? v : (double?)null).ToArray();
            var fitted = new double?[n];
            var coefficients = Enumerable.Range(0, AlmaSmaAnalysis.DEGREE + 1).Select(_ => new double?[n]).ToArray();
            var rSquared = new double?[n];
            var spectrum = new double[]?[n];
            double?[][] Cycles3() => Enumerable.Range(0, AlmaSmaAnalysis.CYCLES).Select(_ => new double?[n]).ToArray();
            var cyclePeriods = Cycles3();
            var cycleAmplitudes = Cycles3();
            var cyclePositions = Cycles3();

            var start = from == null ? 0 : Math.Max(0, bars.FindIndex(b => b.BarDay.Date >= from.Value.Date));
            if (start < 0) { start = n; }
            for (var i = Math.Max(start, AlmaSmaAnalysis.WINDOW - 1); i < n; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // The 120 AlmaSMA values ending at this bar, as AlmaSmaFitService uses (consecutive metrics).
                var window = new double[AlmaSmaAnalysis.WINDOW];
                var complete = true;
                for (var w = 0; w < AlmaSmaAnalysis.WINDOW; w++)
                {
                    var value = alma[i - AlmaSmaAnalysis.WINDOW + 1 + w];
                    if (value == null) { complete = false; break; }
                    window[w] = value.Value;
                }
                if (!complete) { continue; }
                var fit = AlmaSmaAnalysis.Fit(window);
                fitted[i] = fit.Fitted;
                rSquared[i] = fit.RSquared;
                for (var k = 0; k <= AlmaSmaAnalysis.DEGREE; k++) { coefficients[k][i] = fit.Coefficients[k]; }
                var amplitudes = AlmaSmaAnalysis.Spectrum(fit.Residuals).Select(s => s.Amplitude).ToArray();
                spectrum[i] = amplitudes;
                var cycles = AlmaSmaAnalysis.Cycles(fit.Residuals);
                for (var c = 0; c < cycles.Count; c++)
                {
                    cyclePeriods[c][i] = cycles[c].PeriodDays;
                    cycleAmplitudes[c][i] = cycles[c].Amplitude;
                    cyclePositions[c][i] = cycles[c].Position;
                }
            }

            double?[] Slice(double?[] values) => values[start..];
            var dates = bars.Skip(start).Select(b => b.BarDay.ToString("yyyy-MM-dd")).ToArray();
            var (atmCall, atmPut, latest, collected) = await Options(context, symbol, dates, cancellationToken);
            return new StockChartData(
                symbol,
                dates,
                bars.Skip(start).Select(b => b.ClosePrice).ToArray(),
                Slice(alma),
                Slice(fitted),
                coefficients.Select(Slice).ToArray(),
                Slice(rSquared),
                Enumerable.Range(1, AlmaSmaAnalysis.WINDOW / 2).Select(k => (double)AlmaSmaAnalysis.WINDOW / k).ToArray(),
                spectrum[start..],
                cyclePeriods.Select(Slice).ToArray(),
                cycleAmplitudes.Select(Slice).ToArray(),
                cyclePositions.Select(Slice).ToArray(),
                atmCall, atmPut, latest, collected);
        }

        /// <summary>
        /// The at-the-money call and put spread % per day, and the latest snapshot. A snapshot taken before the open (the
        /// scheduled run) belongs to the previous trading day's bar, so each is placed on the last bar on or before its date.
        /// </summary>
        private static async Task<(double?[]? Call, double?[]? Put, OptionSnapshot? Latest, bool Collected)> Options(
            SqliteStocksContext context, string symbol, string[] dates, CancellationToken cancellationToken)
        {
            if (!await TableExists(context, "OptionSpreads", cancellationToken)) { return (null, null, null, false); }
            var rows = await context.OptionSpreads.AsNoTracking().Where(o => o.Symbol == symbol).ToListAsync(cancellationToken);
            var call = new double?[dates.Length];
            var put = new double?[dates.Length];
            OptionSnapshot? latest = null;
            foreach (var day in rows.GroupBy(o => o.SnapshotDate.Date).OrderBy(g => g.Key))
            {
                var quotes = day.ToList();
                var price = quotes[0].UnderlyingPrice;
                var atm = quotes.Select(q => q.StrikePrice).Distinct().OrderBy(k => Math.Abs(k - price)).ThenBy(k => k).First();
                var index = Array.FindLastIndex(dates, d => string.CompareOrdinal(d, day.Key.ToString("yyyy-MM-dd")) <= 0);
                if (index >= 0)
                {
                    call[index] = quotes.FirstOrDefault(q => q.StrikePrice == atm && q.PutCall == "CALL")?.SpreadPercent;
                    put[index] = quotes.FirstOrDefault(q => q.StrikePrice == atm && q.PutCall == "PUT")?.SpreadPercent;
                }
                OptionQuote? Quote(NumbersGoUp.Models.OptionSpread? q) => q == null ? null : new OptionQuote(q.Bid, q.Ask, q.Spread, q.SpreadPercent, q.OpenInterest, q.TotalVolume);
                latest = new OptionSnapshot(day.Key.ToString("yyyy-MM-dd"), quotes[0].ExpirationDate.ToString("yyyy-MM-dd"), quotes[0].DaysToExpiration, price,
                    quotes.GroupBy(q => q.StrikePrice).OrderBy(g => g.Key)
                        .Select(g => new OptionStrikeQuotes(g.Key, Quote(g.FirstOrDefault(q => q.PutCall == "CALL")), Quote(g.FirstOrDefault(q => q.PutCall == "PUT"))))
                        .ToArray());
            }
            return (call, put, latest, true);
        }

        private static async Task<bool> TableExists(SqliteStocksContext context, string table, CancellationToken cancellationToken)
        {
            var connection = context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open) { await connection.OpenAsync(cancellationToken); }
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = $name";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "$name";
            parameter.Value = table;
            command.Parameters.Add(parameter);
            return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken)) > 0;
        }
    }
}
