using AngleSharp.Dom;
using Bunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NGUInterface.Components.Pages;
using NGUInterface.Components.Shared;
using NGUInterface.Services;
using NumbersGoUp.Local;
using NumbersGoUp.Models;
using NumbersGoUp.Utils;

namespace NGUInterface.Tests
{
    /// <summary>The Tickers page against a temporary database.</summary>
    public sealed class TickersPageTests : BunitContext
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-tickers-").FullName;
        private readonly string _connectionString;

        public TickersPageTests()
        {
            _connectionString = $"Data Source={Path.Combine(_dir, "stocks.db")}";
            SqliteDatabase.Initialize(_connectionString, NullLogger.Instance, CancellationToken.None).GetAwaiter().GetResult();
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:sqlite"] = _connectionString }).Build();
            Services.AddSingleton(new TickerTableReader(config));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(_dir, true);
        }

        private void Seed()
        {
            var options = new DbContextOptionsBuilder<SqliteStocksContext>();
            SqliteDatabase.Configure(options, _connectionString);
            using var context = new SqliteStocksContext(options.Options);
            var updated = new DateTime(2026, 12, 21, 14, 15, 0, DateTimeKind.Utc);
            context.Tickers.AddRange(
                new Ticker { Symbol = "MSFT", Sector = "Technology", PerformanceVector = 70.5, Earnings = 142e9, DividendYield = 0.0087, SMASMAAvg = 5.48, SMASMAStDev = 35.6, LastCalculatedPerformance = updated },
                new Ticker { Symbol = "NVDA", Sector = "", PerformanceVector = 99.5, Earnings = 224e9, DividendYield = 0.0071, LastCalculatedPerformance = updated },
                new Ticker { Symbol = "XOM", Sector = "Energy", PerformanceVector = 12.25, LastCalculatedPerformance = updated });
            context.TickerBank.AddRange(
                new BankTicker { Symbol = "NVDA", PerformanceVector = 100, MarketCap = 3.398e12, PERatio = 15.17, DividendYield = 0.0071, Shares = 24.063e9, LastCalculatedFinancials = updated },
                new BankTicker { Symbol = "MU", PerformanceVector = 77.2, MarketCap = 911.7e9, PERatio = 7.27, DividendYield = 0.00074, Shares = 1.13e9, LastCalculatedFinancials = updated });
            context.SaveChanges();
            new SqliteTickerPickStore(_connectionString).Save(new[] { new TickerPickEntry("NVDA", 69.3385), new TickerPickEntry("MSFT", 68.4079) }).GetAwaiter().GetResult();
        }

        private static string[] Column(IRenderedComponent<Tickers> page, int index) =>
            page.FindAll("table.data-table tbody tr").Select(tr => tr.Children[index].TextContent.Trim()).ToArray();

        private static IElement Header(IRenderedComponent<Tickers> page, string text) =>
            page.FindAll("table.data-table th button").First(b => b.TextContent.StartsWith(text));

        [Fact]
        public void ShowsTheTickers_BestPerformanceFirst_WithPickScores()
        {
            Seed();
            var page = Render<Tickers>();

            page.WaitForAssertion(() => Assert.Equal(new[] { "NVDA", "MSFT", "XOM" }, Column(page, 1)));
            Assert.Equal(new[] { "69.3385", "68.4079", "" }, Column(page, 4));
            Assert.Contains("Tickers (3)", page.Markup);
            Assert.Contains("Ticker bank (2)", page.Markup);
            var msft = page.FindAll("table.data-table tbody tr")[1];
            Assert.Equal("$142.0B", msft.Children[5].TextContent);
            Assert.Equal("0.87%", msft.Children[6].TextContent);
            Assert.Equal("5.48 ± 35.60", msft.Children[7].TextContent);
        }

        [Fact]
        public void TheBank_ShowsFundamentals()
        {
            Seed();
            var page = Render<Tickers>();

            page.FindAll(".segmented button").First(b => b.TextContent.StartsWith("Ticker bank")).Click();

            page.WaitForAssertion(() => Assert.Equal(new[] { "NVDA", "MU" }, Column(page, 1)));
            Assert.Equal(new[] { "$3.40T", "$911.7B" }, Column(page, 5));
            Assert.Equal(new[] { "69.3385", "" }, Column(page, 4));
            Assert.Equal(new[] { "24.06B", "1.13B" }, Column(page, 14));
        }

        [Fact]
        public void ClickingAHeader_Sorts_AndAgainReverses()
        {
            Seed();
            var page = Render<Tickers>();
            page.WaitForAssertion(() => Assert.Equal(3, Column(page, 1).Length));

            Header(page, "Ticker").Click();
            Assert.Equal(new[] { "MSFT", "NVDA", "XOM" }, Column(page, 1));
            Header(page, "Ticker").Click();
            Assert.Equal(new[] { "XOM", "NVDA", "MSFT" }, Column(page, 1));

            // Numbers sort largest first, with blanks last either way.
            Header(page, "Pick score").Click();
            Assert.Equal(new[] { "NVDA", "MSFT", "XOM" }, Column(page, 1));
            Header(page, "Pick score").Click();
            Assert.Equal(new[] { "MSFT", "NVDA", "XOM" }, Column(page, 1));
        }

        [Fact]
        public void TheRank_IsThePlaceByPerformance_HoweverTheTableIsSortedOrFiltered()
        {
            Seed();
            var page = Render<Tickers>();

            page.WaitForAssertion(() => Assert.Equal(new[] { "1", "2", "3" }, Column(page, 0)));
            Assert.Equal(new[] { "Rank", "Ticker" }, page.FindAll("table.data-table th").Take(2).Select(th => th.TextContent.Trim()));

            Header(page, "Ticker").Click(); // MSFT, NVDA, XOM
            Assert.Equal(new[] { "2", "1", "3" }, Column(page, 0));

            // Unlike the other numbers, the best rank comes first.
            Header(page, "Rank").Click();
            Assert.Equal(new[] { "1", "2", "3" }, Column(page, 0));
            Header(page, "Rank").Click();
            Assert.Equal(new[] { "3", "2", "1" }, Column(page, 0));

            page.Find("input[type=search]").Input("energy");
            Assert.Equal(new[] { "3" }, Column(page, 0));

            page.Find("input[type=search]").Input("");
            page.FindAll(".segmented button").First(b => b.TextContent.StartsWith("Ticker bank")).Click();
            Assert.Equal(new[] { "1", "2" }, Column(page, 0));
        }

        [Fact]
        public void TheFilter_MatchesTickerOrSector()
        {
            Seed();
            var page = Render<Tickers>();
            page.WaitForAssertion(() => Assert.Equal(3, Column(page, 1).Length));

            page.Find("input[type=search]").Input("energy");

            Assert.Equal(new[] { "XOM" }, Column(page, 1));
            page.Find("input[type=search]").Input("zzz");
            Assert.Contains("No rows match the filter.", page.Markup);
        }

        [Fact]
        public void AnEmptyDatabase_SaysSo()
        {
            var page = Render<Tickers>();

            page.WaitForAssertion(() => Assert.Contains("No tickers yet", page.Markup));
        }

        [Theory]
        [InlineData(3.398e12, "$3.40T")]
        [InlineData(911.7e9, "$911.7B")]
        [InlineData(12.34e6, "$12.3M")]
        [InlineData(950, "$950")]
        [InlineData(-2.5e9, "$-2.5B")]
        public void Money_IsShortened(double value, string expected) => Assert.Equal(expected, CellFormat.Money(value));

        [Fact]
        public void OtherFormats()
        {
            Assert.Equal("0.71%", CellFormat.Percent(0.0071));
            Assert.Equal("24.06B", CellFormat.Count(24.063e9));
            Assert.Equal("", CellFormat.Decimal(double.NaN));
            Assert.Equal("", CellFormat.Time(null));
        }
    }
}
