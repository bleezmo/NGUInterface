using System.Net;
using System.Text;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NGUInterface.Components.Pages;
using NGUInterface.Services;
using NumbersGoUp.Local;
using NumbersGoUp.Utils;
using NumbersGoUpBase.Services;

namespace NGUInterface.Tests
{
    /// <summary>A temporary database whose TickerPicks table starts with the given CSV, and a fake fund download. Never touches the network.</summary>
    internal sealed class PicksFixture : IDisposable
    {
        private const string HEADER = "Ticker,Name,Sector,Asset Class,Market Value,Weight (%),Notional Value,Quantity,Price,Location,Exchange,Currency,FX Rate,Market Currency,Accrual Date";
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-picks-").FullName;
        public string BackupFile => Path.Combine(_dir, "ticker_picks.previous.csv");
        public FakeDownload Http { get; } = new();
        public TickerPickEditor Editor { get; }

        public PicksFixture(string picks)
        {
            var connectionString = $"Data Source={Path.Combine(_dir, "stocks.db")}";
            SqliteDatabase.Initialize(connectionString, NullLogger.Instance, CancellationToken.None).GetAwaiter().GetResult();
            new SqliteTickerPickStore(connectionString).Save(TickerPickSelection.ReadCsv(new StringReader(picks))).GetAwaiter().GetResult();
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:sqlite"] = connectionString,
                ["TickerPicks:BackupFile"] = BackupFile,
                ["TickerPicks:TopCount"] = "2",
                ["TickerPicks:SectorTotal"] = "2",
            }).Build();
            Editor = new TickerPickEditor(config, new FakeFactory(Http), NullLoggerFactory.Instance);
        }

        /// <summary>An iShares-style holdings download with US equities of the given (symbol, sector, market value).</summary>
        public static string Fund(params (string Symbol, string Sector, double Value)[] holdings) =>
            "iShares Core S&P Total U.S. Stock Market ETF\nFund Holdings as of,\"Dec 18, 2026\"\n\n" + HEADER + "\n"
            + string.Join("\n", holdings.Select(h => $"\"{h.Symbol}\",\"{h.Symbol} INC\",\"{h.Sector}\",\"Equity\",\"{h.Value:0.00}\",\"1\",\"0\",\"1\",\"1\",\"United States\",\"NYSE\",\"USD\",\"1.00\",\"USD\",\"-\""))
            + "\n\n\"Legal notes.\"\n";

        public void Dispose()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(_dir, true);
        }

        internal sealed class FakeDownload : HttpMessageHandler
        {
            public string Body { get; set; } = string.Empty;
            public int Requests { get; private set; }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Body, Encoding.UTF8, "text/csv") });
            }
        }

        private sealed class FakeFactory(HttpMessageHandler handler) : IHttpClientFactory
        {
            public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
        }
    }

    public sealed class TickerPickEditorTests : IDisposable
    {
        private readonly PicksFixture _f = new("Ticker,Score\r\nMSFT,100\r\nAAPL,90\r\nADM,40\r\n");

        public void Dispose() => _f.Dispose();

        private async Task<string[]> Symbols() => (await _f.Editor.Load()).Select(r => r.Symbol).ToArray();

        [Fact]
        public async Task Load_ReadsThePicksInFileOrder()
        {
            var rows = await _f.Editor.Load();

            Assert.Equal(new[] { new TickerPickEntry("MSFT", 100), new TickerPickEntry("AAPL", 90), new TickerPickEntry("ADM", 40) }, rows);
        }

        [Fact]
        public async Task Add_InsertsAboveATicker_WithItsScore()
        {
            var row = await _f.Editor.Add(" hsy ", "AAPL");

            Assert.Equal(new TickerPickEntry("HSY", 90), row);
            Assert.Equal(new[] { "MSFT", "HSY", "AAPL", "ADM" }, await Symbols());
        }

        [Fact]
        public async Task Add_AtTheEnd_TakesTheLastScore()
        {
            Assert.Equal(40, (await _f.Editor.Add("CF", null)).Score);
            Assert.Equal("CF", (await Symbols()).Last());
        }

        [Fact]
        public async Task Add_ToAnEmptyList_Scores100()
        {
            using var empty = new PicksFixture("Ticker,Score\n");
            Assert.Equal(100, (await empty.Editor.Add("CF", null)).Score);
        }

        [Theory]
        [InlineData("AAPL")]
        [InlineData("not a ticker")]
        [InlineData("")]
        public async Task Add_RejectsDuplicatesAndNonSymbols(string symbol)
        {
            await Assert.ThrowsAnyAsync<Exception>(() => _f.Editor.Add(symbol, null));
            Assert.Equal(new[] { "MSFT", "AAPL", "ADM" }, await Symbols());
        }

        [Fact]
        public async Task Remove_DropsTheTicker()
        {
            await _f.Editor.Remove("AAPL");

            Assert.Equal(new[] { "MSFT", "ADM" }, await Symbols());
        }

        [Fact]
        public async Task Refresh_ReplacesTheList_AndListsTheOldPicksItDropped()
        {
            _f.Http.Body = PicksFixture.Fund(("AAPL", "Tech", 300), ("NVDA", "Tech", 200), ("XOM", "Energy", 100));

            var result = await _f.Editor.Refresh();

            // Top 2 by weight (AAPL, NVDA) plus 1 a sector (AAPL, XOM).
            Assert.Equal(new[] { "AAPL", "NVDA", "XOM" }, await Symbols());
            Assert.Equal(3, result.Count);
            Assert.Equal(new[] { new TickerPickEntry("MSFT", 100), new TickerPickEntry("ADM", 40) }, _f.Editor.Missing);
            Assert.Equal(new[] { "Ticker,Score,Sector,Name", "MSFT,100,,", "AAPL,90,,", "ADM,40,," }, File.ReadAllLines(_f.BackupFile));
        }

        [Fact]
        public async Task ReAdding_AMissingPick_TakesTheScoreBelow_AndClearsItFromTheList()
        {
            _f.Http.Body = PicksFixture.Fund(("AAPL", "Tech", 300), ("NVDA", "Tech", 200), ("XOM", "Energy", 100));
            await _f.Editor.Refresh();

            var row = await _f.Editor.Add("ADM", "XOM");

            Assert.Equal(new TickerPickEntry("ADM", 33.3333), row);
            Assert.Equal(new[] { "AAPL", "NVDA", "ADM", "XOM" }, await Symbols());
            Assert.Equal(new[] { "MSFT" }, _f.Editor.Missing.Select(m => m.Symbol));
        }

        [Fact]
        public async Task ADroppedPickStillInTheFund_GetsItsSector_WhenAddedBack()
        {
            _f.Http.Body = PicksFixture.Fund(("AAPL", "Tech", 300), ("NVDA", "Tech", 200), ("XOM", "Energy", 100), ("ADM", "Staples", 50));
            // With three sectors, a SectorTotal of 2 adds no picks by sector: only AAPL and NVDA are picked.
            await _f.Editor.Refresh();

            Assert.Equal(new[] { new TickerPickEntry("MSFT", 100), new TickerPickEntry("ADM", 40, "Staples") }, _f.Editor.Missing);
            Assert.Equal("Staples", (await _f.Editor.Add("ADM", null)).Sector);
            Assert.Equal("Staples", (await _f.Editor.Load()).Single(p => p.Symbol == "ADM").Sector);
        }

        [Fact]
        public async Task AFailedRefresh_KeepsThePicks()
        {
            _f.Http.Body = "<html>unavailable</html>";

            await Assert.ThrowsAsync<InvalidDataException>(() => _f.Editor.Refresh());

            Assert.Equal(new[] { "MSFT", "AAPL", "ADM" }, await Symbols());
            Assert.Empty(_f.Editor.Missing);
        }
    }

    /// <summary>The Picks page against a temporary picks file.</summary>
    public sealed class PicksPageTests : BunitContext
    {
        private readonly PicksFixture _f = new("Ticker,Score,Sector,Name\nMSFT,100,Tech,MICROSOFT\nAAPL,90,Tech,APPLE\nADM,40,Staples,ARCHER\n");

        public PicksPageTests()
        {
            Services.AddSingleton(_f.Editor);
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _f.Dispose();
        }

        private static IElement Button(IRenderedComponent<Picks> page, string text) => page.FindAll("button").First(b => b.TextContent.Trim() == text);
        private static string[] Tickers(IRenderedComponent<Picks> page) => page.FindAll("table.picks tbody tr td:nth-child(2)").Select(td => td.TextContent.Trim()).ToArray();

        [Fact]
        public void ShowsThePicksInOrder()
        {
            var page = Render<Picks>();

            Assert.Equal(new[] { "MSFT", "AAPL", "ADM" }, Tickers(page));
            Assert.Contains("3 picks", page.Find(".picks-file").TextContent);
        }

        [Fact]
        public void AddAbove_ThenAdd_InsertsWithThatTickersScore()
        {
            var page = Render<Picks>();

            page.FindAll("table.picks tbody tr")[2].QuerySelectorAll("button").First(b => b.TextContent == "Add above").Click();
            page.Find("input.symbol").Input("cf");
            page.WaitForAssertion(() => Assert.Contains("Score: 40", page.Find(".add-pick").TextContent));
            page.Find("form.add-pick").Submit();

            page.WaitForAssertion(() => Assert.Equal(new[] { "MSFT", "AAPL", "CF", "ADM" }, Tickers(page)));
            Assert.Contains("Added CF with score 40", page.Markup);
        }

        [Fact]
        public void Remove_TakesTheTickerOut()
        {
            var page = Render<Picks>();

            page.FindAll("table.picks tbody tr")[1].QuerySelectorAll("button").First(b => b.TextContent == "Remove").Click();

            page.WaitForAssertion(() => Assert.Equal(new[] { "MSFT", "ADM" }, Tickers(page)));
        }

        [Fact]
        public void Refresh_AsksFirst_ThenListsTheMissingPicks_WhichCanBeReAdded()
        {
            _f.Http.Body = PicksFixture.Fund(("AAPL", "Tech", 300), ("NVDA", "Tech", 200), ("XOM", "Energy", 100));
            var page = Render<Picks>();

            Button(page, "Refresh from download").Click();
            Assert.Equal(0, _f.Http.Requests);
            Button(page, "Replace the picks").Click();

            page.WaitForAssertion(() => Assert.Equal(new[] { "AAPL", "NVDA", "XOM" }, Tickers(page)));
            Assert.Equal(new[] { "MSFT", "ADM" }, page.FindAll(".missing-list li strong").Select(s => s.TextContent));

            page.FindAll(".missing-list li")[1].QuerySelectorAll("button").First(b => b.TextContent == "Re-add").Click();
            Assert.Equal("ADM", page.Find("input.symbol").GetAttribute("value"));
            page.Find(".add-pick select").Change("XOM");
            page.Find("form.add-pick").Submit();

            page.WaitForAssertion(() => Assert.Equal(new[] { "AAPL", "NVDA", "ADM", "XOM" }, Tickers(page)));
            Assert.Equal(new[] { "MSFT" }, page.FindAll(".missing-list li strong").Select(s => s.TextContent));
        }

        [Fact]
        public void Cancel_LeavesThePicksAlone()
        {
            var page = Render<Picks>();

            Button(page, "Refresh from download").Click();
            Button(page, "Cancel").Click();

            Assert.Empty(page.FindAll(".confirm"));
            Assert.Equal(0, _f.Http.Requests);
        }
    }
}
