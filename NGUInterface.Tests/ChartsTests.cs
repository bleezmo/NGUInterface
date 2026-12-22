using Bunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NGUInterface.Components.Pages;
using NGUInterface.Services;
using NumbersGoUp.Local;
using NumbersGoUp.Models;
using NumbersGoUp.Utils;

namespace NGUInterface.Tests
{
    /// <summary>A temporary stocks database with generated prices and AlmaSMA values.</summary>
    internal sealed class ChartDatabase : IDisposable
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-charts-").FullName;
        public IConfiguration Config { get; }
        public static readonly DateTime First = new(2025, 1, 6);

        public ChartDatabase()
        {
            Config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:sqlite"] = $"Data Source={Path.Combine(_dir, "stocks.db")}" }).Build();
            SqliteDatabase.Initialize(SqliteDatabase.GetConnectionString(Config), NullLogger.Instance, CancellationToken.None).GetAwaiter().GetResult();
        }

        public SqliteStocksContext Open()
        {
            var options = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(options, SqliteDatabase.GetConnectionString(Config));
            return new SqliteStocksContext(options.Options);
        }

        public static double Alma(int i) => 30 * Math.Sin(i / 25.0) + 8 * Math.Cos(i * 2 * Math.PI / 20);

        /// <summary>Adds a ticker with <paramref name="days"/> weekday bars; AlmaSMA starts at bar <paramref name="metricsFrom"/>.</summary>
        public void Add(string symbol, int days, int metricsFrom = 0)
        {
            using var context = Open();
            var ticker = new Ticker { Symbol = symbol };
            context.Tickers.Add(ticker);
            var day = First;
            for (var i = 0; i < days; i++)
            {
                while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) { day = day.AddDays(1); }
                var bar = new HistoryBar { Symbol = symbol, Ticker = ticker, BarDay = day.AddHours(5), BarDayMilliseconds = new DateTimeOffset(day.AddHours(5), TimeSpan.Zero).ToUnixTimeMilliseconds(), ClosePrice = 100 + i };
                context.HistoryBars.Add(bar);
                if (i >= metricsFrom) { context.BarMetrics.Add(new BarMetric { Symbol = symbol, HistoryBar = bar, BarDay = bar.BarDay, BarDayMilliseconds = bar.BarDayMilliseconds, AlmaSMA = Alma(i) }); }
                day = day.AddDays(1);
            }
            context.SaveChanges();
        }

        /// <summary>A day's snapshot: calls and puts at the given strikes; spread % = strike / 100 for calls, strike / 50 for puts.</summary>
        public void AddOptions(string symbol, DateTime snapshotDate, double underlying, params double[] strikes)
        {
            using var context = Open();
            foreach (var strike in strikes)
            {
                foreach (var (putCall, percent) in new[] { ("CALL", strike / 100), ("PUT", strike / 50) })
                {
                    context.OptionSpreads.Add(new OptionSpread
                    {
                        Symbol = symbol, SnapshotDate = snapshotDate, ExpirationDate = new DateTime(2027, 6, 17), DaysToExpiration = 183, PutCall = putCall,
                        StrikePrice = strike, OptionSymbol = $"{symbol} {putCall[0]}{strike}", Bid = 10, Ask = 10.5, Spread = 0.5, SpreadPercent = percent,
                        OpenInterest = 42, TotalVolume = 3, UnderlyingPrice = underlying
                    });
                }
            }
            context.SaveChanges();
        }

        public void DropOptionsTable()
        {
            using var context = Open();
            context.Database.ExecuteSqlRaw("DROP TABLE OptionSpreads");
        }

        public void Dispose()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            // A page may still be reading in the background when a test ends; retry, then leave the temp folder rather than fail.
            for (var attempt = 0; attempt < 20; attempt++)
            {
                try { Directory.Delete(_dir, true); return; }
                catch (IOException) { Thread.Sleep(100); Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); }
                catch (UnauthorizedAccessException) { Thread.Sleep(100); }
            }
        }
    }

    public sealed class StockChartReaderTests : IDisposable
    {
        private readonly ChartDatabase _db = new();
        private readonly StockChartReader _reader;

        public StockChartReaderTests() => _reader = new StockChartReader(_db.Config);
        public void Dispose() => _db.Dispose();

        [Fact]
        public async Task Symbols_AreTheTickerListAlphabetically()
        {
            _db.Add("MSFT", 5);
            _db.Add("AAPL", 5);

            Assert.Equal(new[] { "AAPL", "MSFT" }, await _reader.Symbols());
        }

        [Fact]
        public async Task EveryDayHasAPrice_AndTheFitStartsOnce120AlmaSmaValuesExist()
        {
            _db.Add("MSFT", 300, metricsFrom: 20); // AlmaSMA from bar 20, so the first fit is at bar 139

            var data = (await _reader.Load("MSFT", null))!;

            Assert.Equal(300, data.Dates.Length);
            Assert.Equal(new[] { 100.0, 101.0 }, data.Close.Take(2));
            Assert.Null(data.AlmaSma[19]);
            Assert.Equal(ChartDatabase.Alma(20), data.AlmaSma[20]);
            Assert.Null(data.Fitted[138]);
            Assert.NotNull(data.Fitted[139]);
            Assert.All(Enumerable.Range(0, 139), i => Assert.Null(data.Spectrum[i]));
            Assert.All(data.Coefficients, c => Assert.Equal(300, c.Length));
        }

        [Fact]
        public async Task FitsAndSpectrumMatchTheRunnersAnalysis()
        {
            _db.Add("MSFT", 300);

            var data = (await _reader.Load("MSFT", null))!;

            var window = Enumerable.Range(300 - 120, 120).Select(ChartDatabase.Alma).ToArray();
            var fit = AlmaSmaAnalysis.Fit(window);
            Assert.Equal(fit.Fitted, data.Fitted[^1]!.Value, 10);
            for (var k = 0; k < 5; k++) { Assert.Equal(fit.Coefficients[k], data.Coefficients[k][^1]!.Value, 10); }
            Assert.Equal(fit.RSquared, data.RSquared[^1]!.Value, 10);
            Assert.Equal(AlmaSmaAnalysis.Spectrum(fit.Residuals).Select(s => s.Amplitude), data.Spectrum[^1]!);
            var cycles = AlmaSmaAnalysis.Cycles(fit.Residuals);
            Assert.NotEmpty(cycles);
            for (var c = cycles.Count; c < 3; c++) { Assert.Null(data.CyclePeriods[c][^1]); } // fewer peaks than 3: the rest are empty
            for (var c = 0; c < cycles.Count; c++)
            {
                Assert.Equal(cycles[c].PeriodDays, data.CyclePeriods[c][^1]);
                Assert.Equal(cycles[c].Amplitude, data.CycleAmplitudes[c][^1]);
                Assert.Equal(cycles[c].Position, data.CyclePositions[c][^1]);
            }
            Assert.Null(data.CyclePeriods[0][0]); // no fit yet on the first day
            Assert.Equal(60, data.Periods.Length);
            Assert.Equal((120.0, 2.0), (data.Periods[0], data.Periods[^1]));
        }

        [Fact]
        public async Task APeriodShowsOnlyItsDays_ButFitsUseTheEarlierHistory()
        {
            _db.Add("MSFT", 300);
            var all = (await _reader.Load("MSFT", null))!;

            var from = DateTime.Parse(all.Dates[250]);
            var recent = (await _reader.Load("MSFT", from))!;

            Assert.Equal(all.Dates.Skip(250), recent.Dates);
            Assert.Equal(all.Fitted.Skip(250), recent.Fitted);
            Assert.NotNull(recent.Spectrum[0]);
        }

        [Fact]
        public async Task OptionSpreads_ATheMoneyPerDay_OnTheLastBarOnOrBeforeTheSnapshot()
        {
            _db.Add("MSFT", 10); // weekdays from Mon 2025-01-06 to Fri 2025-01-17
            _db.AddOptions("MSFT", new DateTime(2025, 1, 7), 101.4, 95, 100, 105);   // nearest strike to 101.4: 100
            _db.AddOptions("MSFT", new DateTime(2025, 1, 11), 103.0, 95, 100, 105);  // a Saturday: belongs to Friday's bar; nearest: 105

            var data = (await _reader.Load("MSFT", null))!;

            Assert.True(data.OptionsCollected);
            Assert.Equal(1.0, data.AtmCallSpreadPercent![Array.IndexOf(data.Dates, "2025-01-07")]);
            Assert.Equal(2.0, data.AtmPutSpreadPercent![Array.IndexOf(data.Dates, "2025-01-07")]);
            Assert.Equal(1.05, data.AtmCallSpreadPercent[Array.IndexOf(data.Dates, "2025-01-10")]);
            Assert.Equal(2, data.AtmCallSpreadPercent.Count(v => v != null));
        }

        [Fact]
        public async Task OptionSpreads_LatestSnapshotByStrike()
        {
            _db.Add("MSFT", 10);
            _db.AddOptions("MSFT", new DateTime(2025, 1, 7), 101.4, 95, 100);
            _db.AddOptions("MSFT", new DateTime(2025, 1, 10), 103.0, 100, 105, 110);

            var latest = (await _reader.Load("MSFT", null))!.LatestOptions!;

            Assert.Equal(("2025-01-10", "2027-06-17", 183, 103.0), (latest.Date, latest.Expiration, latest.DaysToExpiration, latest.UnderlyingPrice));
            Assert.Equal(new[] { 100.0, 105.0, 110.0 }, latest.Strikes.Select(s => s.Strike));
            Assert.Equal((1.1, 2.2), (latest.Strikes[2].Call!.SpreadPercent, latest.Strikes[2].Put!.SpreadPercent));
            Assert.Equal((10.0, 10.5, 0.5, 42L, 3L), (latest.Strikes[0].Call!.Bid, latest.Strikes[0].Call!.Ask, latest.Strikes[0].Call!.Spread, latest.Strikes[0].Call!.OpenInterest, latest.Strikes[0].Call!.Volume));
        }

        [Fact]
        public async Task OptionSpreads_NoneForThisStock()
        {
            _db.Add("AGCO", 10);
            _db.AddOptions("MSFT", new DateTime(2025, 1, 7), 100, 100);

            var data = (await _reader.Load("AGCO", null))!;

            Assert.True(data.OptionsCollected);
            Assert.Null(data.LatestOptions);
            Assert.All(data.AtmCallSpreadPercent!, v => Assert.Null(v));
        }

        [Fact]
        public async Task OptionSpreads_BeforeTheTableExists()
        {
            _db.Add("MSFT", 10);
            _db.DropOptionsTable();

            var data = (await _reader.Load("MSFT", null))!;

            Assert.False(data.OptionsCollected);
            Assert.Null(data.AtmCallSpreadPercent);
            Assert.Null(data.LatestOptions);
            Assert.Equal(10, data.Close.Length);
        }

        [Theory]
        [InlineData(0.0, "near peak (0.00)")]
        [InlineData(0.95, "near peak (0.95)")]
        [InlineData(0.25, "falling (0.25)")]
        [InlineData(0.5, "near trough (0.50)")]
        [InlineData(0.7, "rising (0.70)")]
        [InlineData(null, "–")]
        public void CyclePositions_AreDescribedInWords(double? position, string expected)
        {
            Assert.Equal(expected, Charts.Position(position));
        }

        [Fact]
        public async Task UnknownStock_ReturnsNothing()
        {
            Assert.Null(await _reader.Load("NONE", null));
        }
    }

    public sealed class ChartsPageTests : BunitContext
    {
        private readonly ChartDatabase _db = new();
        private readonly BunitJSModuleInterop _charts;

        public ChartsPageTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
            _charts = JSInterop.SetupModule("./js/stockcharts.js");
            Services.AddSingleton(new StockChartReader(_db.Config));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _db.Dispose();
        }

        [Fact]
        public void ShowsMsftByDefault_WithTheChartsAndATable()
        {
            _db.Add("AAPL", 200);
            _db.Add("MSFT", 200);

            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.Equal("MSFT", page.Find("select").GetAttribute("value") ?? page.Find("select option[selected]")?.TextContent));
            page.WaitForAssertion(() => Assert.Equal(new[] { "price", "alma", "coefficients", "spectrum", "options" }, page.FindAll("[data-chart]").Select(c => c.GetAttribute("data-chart"))));
            Assert.True(page.Find("[data-chart=options]").HasAttribute("hidden")); // no option spreads for this stock
            page.WaitForAssertion(() => Assert.Equal(60, page.FindAll(".table-view tbody tr").Count));
            Assert.Contains("Cycle 3", page.Find(".table-view thead").TextContent);
            Assert.Matches(@"^\d+(\.\d)?d · size \d+\.\d · (near peak|falling|near trough|rising) \(\d\.\d\d\)$", page.FindAll(".table-view tbody tr")[0].Children[10].TextContent);
            page.WaitForAssertion(() => _charts.VerifyInvoke("render"));
        }

        [Fact]
        public void ShowsTheOptionCharts_WhenThereAreSpreads()
        {
            _db.Add("MSFT", 200);
            _db.AddOptions("MSFT", ChartDatabase.First.AddDays(250), 300, 295, 300, 305);

            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.Equal(new[] { "price", "alma", "coefficients", "spectrum", "options", "strikes" }, page.FindAll("[data-chart]").Select(c => c.GetAttribute("data-chart"))));
            Assert.Contains("expiring 2027-06-17 (183 days)", page.Markup);
            Assert.Equal(3, page.FindAll(".table-view").Last().QuerySelectorAll("tbody tr").Length);
        }

        [Fact]
        public void SaysWhenAStockHasNoOptionSpreads()
        {
            _db.Add("MSFT", 200);

            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.Contains("No option spreads for MSFT yet", page.Markup));
            Assert.Empty(page.FindAll("[data-chart=strikes]"));
        }

        [Fact]
        public void EveryChartHasAToggle_AllShownAtFirst()
        {
            _db.Add("MSFT", 200);

            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.Equal(Charts.ChartNames.Length, page.FindAll(".chart-toggles button").Count));
            Assert.All(page.FindAll(".chart-toggles button"), b => Assert.Equal("true", b.GetAttribute("aria-pressed")));
            Assert.All(page.FindAll(".chart-card"), c => Assert.False(c.HasAttribute("hidden")));
        }

        [Fact]
        public void TogglingAChart_HidesItAndRemembersIt_ThenShowsItAgain()
        {
            _db.Add("MSFT", 200);
            var page = Render<Charts>();
            page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".chart-toggles button")));
            AngleSharp.Dom.IElement Button() => page.FindAll(".chart-toggles button").Single(b => b.TextContent == "Fourier");

            Button().Click();

            page.WaitForAssertion(() => Assert.True(page.Find("[data-card=spectrum]").HasAttribute("hidden")));
            Assert.Equal("false", Button().GetAttribute("aria-pressed"));
            Assert.False(page.Find("[data-card=price]").HasAttribute("hidden"));
            var saved = _charts.Invocations.Where(i => i.Identifier == "saveHidden").Select(i => (string[])i.Arguments[0]!).Last();
            Assert.Equal(new[] { "spectrum" }, saved);

            Button().Click();

            page.WaitForAssertion(() => Assert.False(page.Find("[data-card=spectrum]").HasAttribute("hidden")));
            Assert.Empty(_charts.Invocations.Where(i => i.Identifier == "saveHidden").Select(i => (string[])i.Arguments[0]!).Last());
        }

        [Fact]
        public void SavedChoices_AreAppliedWhenThePageOpens_IgnoringUnknownCharts()
        {
            _db.Add("MSFT", 200);
            _charts.Setup<string[]?>("loadHidden").SetResult(new[] { "price", "coefficients", "no-such-chart" });

            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.True(page.Find("[data-card=price]").HasAttribute("hidden")));
            Assert.True(page.Find("[data-card=coefficients]").HasAttribute("hidden"));
            Assert.False(page.Find("[data-card=alma]").HasAttribute("hidden"));
            Assert.Equal(2, page.FindAll(".chart-toggles button[aria-pressed=false]").Count);
        }

        [Fact]
        public void FourierBands_CanBeHiddenAndShown_AndAreRemembered()
        {
            _db.Add("MSFT", 200);
            var page = Render<Charts>();
            page.WaitForAssertion(() => Assert.Equal(Charts.BandNames.Length, page.FindAll(".band-toggles button").Count));
            Assert.All(page.FindAll(".band-toggles button"), b => Assert.Equal("true", b.GetAttribute("aria-pressed")));
            AngleSharp.Dom.IElement Band(int i) => page.Find($".band-toggles button[data-band='{i}']");

            Band(3).Click();
            Band(1).Click();

            page.WaitForAssertion(() => Assert.Equal("false", Band(1).GetAttribute("aria-pressed")));
            Assert.Equal("false", Band(3).GetAttribute("aria-pressed"));
            Assert.Equal("true", Band(0).GetAttribute("aria-pressed"));
            Assert.Equal(new[] { 1, 3 }, (int[])_charts.Invocations.Last(i => i.Identifier == "saveHiddenBands").Arguments[0]!);
            Assert.Equal(new[] { 1, 3 }, (int[])_charts.Invocations.Last(i => i.Identifier == "setHiddenBands").Arguments[1]!);

            Band(1).Click();

            page.WaitForAssertion(() => Assert.Equal("true", Band(1).GetAttribute("aria-pressed")));
            Assert.Equal(new[] { 3 }, (int[])_charts.Invocations.Last(i => i.Identifier == "saveHiddenBands").Arguments[0]!);
        }

        [Fact]
        public void SavedFourierBands_AreAppliedWhenThePageOpens_IgnoringUnknownBands()
        {
            _db.Add("MSFT", 200);
            _charts.Setup<int[]?>("loadHiddenBands").SetResult(new[] { 0, 4, 9 });

            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.Equal("false", page.Find(".band-toggles button[data-band='0']").GetAttribute("aria-pressed")));
            Assert.Equal("false", page.Find(".band-toggles button[data-band='4']").GetAttribute("aria-pressed"));
            Assert.Equal(2, page.FindAll(".band-toggles button[aria-pressed=false]").Count);
            // The draw call comes after the page's last render, so WaitForAssertion (which re-checks on renders) can't see it: poll.
            Eventually(() => _charts.Invocations.Any(i => i.Identifier == "render"));
            Assert.Equal(new[] { 0, 4 }, (int[])_charts.Invocations.Last(i => i.Identifier == "render").Arguments[2]!);
        }

        private static void Eventually(Func<bool> condition)
        {
            var until = DateTime.UtcNow.AddSeconds(5);
            while (!condition())
            {
                if (DateTime.UtcNow > until) { Assert.Fail("Condition not met within 5 seconds."); }
                Thread.Sleep(20);
            }
        }

        [Fact]
        public void WithNoStocks_SaysSo()
        {
            var page = Render<Charts>();

            page.WaitForAssertion(() => Assert.Contains("No stocks in the database yet.", page.Markup));
        }

        [Fact]
        public void ChoosingAPeriod_ReloadsAndMarksIt()
        {
            _db.Add("MSFT", 900);
            var page = Render<Charts>();
            page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".table-view tbody tr")));

            page.FindAll(".segmented button").Single(b => b.TextContent == "All").Click();

            page.WaitForAssertion(() => Assert.Equal("true", page.FindAll(".segmented button").Single(b => b.TextContent == "All").GetAttribute("aria-pressed")));
            // The charts were drawn with the full history (bUnit records module calls on the page or the module, so check both).
            page.WaitForAssertion(() => Assert.Contains(_charts.Invocations.Concat(JSInterop.Invocations).Where(i => i.Identifier == "render"),
                i => i.Arguments.OfType<StockChartData>().Single().Dates.Length == 900), TimeSpan.FromSeconds(5));
        }
    }
}
