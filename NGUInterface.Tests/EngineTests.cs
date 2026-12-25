using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NGUInterface.Services;
using NumbersGoUp;
using NumbersGoUp.Local;
using System.Collections.Concurrent;

namespace NGUInterface.Tests
{
    /// <summary>
    /// The copied engine, run through NGUInterface's <see cref="LocalJobRunner"/> against a temporary database. There are
    /// no Schwab settings and the token points at an empty folder, so sign-in fails before any request is made.
    /// </summary>
    public sealed class EngineTests : IDisposable
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-engine-").FullName;
        private readonly ConcurrentQueue<(LogLevel Level, string Message)> _logs = new();

        public void Dispose()
        {
            Directory.Delete(_dir, true);
        }

        private IConfiguration Config(bool enableTrading = true) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:sqlite"] = $"Data Source={Path.Combine(_dir, "stocks.db")};Pooling=False",
            ["SchwabRefreshTokenFile"] = Path.Combine(_dir, "refresh_token"),
            ["NUMBERS_GO_UP_EXTERNAL"] = _dir,
            ["LocalRunner:EnableTrading"] = enableTrading.ToString(),
        }).Build();

        private LocalJobRunner Runner(IConfiguration config)
        {
            var factory = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Debug).AddProvider(new Capture(_logs)));
            return new LocalJobRunner(config, new HostEnvironment(), factory);
        }

        [Fact]
        public async Task WithoutSchwabSignIn_ARunFailsWithoutAnyRequest()
        {
            var outcome = await Runner(Config()).Run(RunTypes.RUN_BOTH, CancellationToken.None);

            Assert.Equal(RunOutcome.Failed, outcome);
            Assert.Contains(_logs, e => e.Level == LogLevel.Error && e.Message.Contains("No Schwab refresh token found"));
            Assert.Contains(_logs, e => e.Message.Contains("Access token unavailable"));
            Assert.True(File.Exists(Path.Combine(_dir, "stocks.db"))); // the database is created and migrated first
        }

        [Fact]
        public async Task TradeRun_WithTradingDisabled_SkipsTradingAndSucceeds()
        {
            var runner = Runner(Config(enableTrading: false));

            var outcome = await runner.Run(RunTypes.TRADE_RUN, CancellationToken.None);

            Assert.False(runner.TradingEnabled);
            Assert.Equal(RunOutcome.Succeeded, outcome);
            Assert.Contains(_logs, e => e.Level == LogLevel.Warning && e.Message.Contains("Trading is disabled"));
        }

        [Fact]
        public async Task StoppedRun_IsReportedAsCancelled()
        {
            var runner = Runner(Config());
            await runner.Run(RunTypes.TRADE_RUN, CancellationToken.None); // create the database first
            using var stop = new CancellationTokenSource();
            stop.Cancel();

            var job = new LocalJob(Config(), new HostEnvironment(), NullLoggerFactory.Instance, LocalRunnerOptions.FromConfiguration(Config()),
                SqliteDatabase.GetConnectionString(Config()));

            Assert.Equal(RunOutcome.Cancelled, await job.Run(RunTypes.DATA_COLLECT_RUN, stop.Token));
        }

        [Theory]
        [InlineData(RunTypes.RUN_BOTH, new[] { "bank", "data", "trade", "fits", "options" })]
        [InlineData(RunTypes.DATA_COLLECT_RUN, new[] { "bank", "data", "fits", "options" })]
        [InlineData(RunTypes.TRADE_RUN, new[] { "trade" })]
        public async Task CopiedEngine_KeepsTheRunnersStepOrder(string runType, string[] expected)
        {
            var steps = new List<string>();
            await LocalJob.RunSteps(runType, () => { steps.Add("bank"); return Task.CompletedTask; }, () => { steps.Add("data"); return Task.CompletedTask; },
                () => { steps.Add("trade"); return Task.CompletedTask; }, () => { steps.Add("options"); return Task.CompletedTask; }, () => { steps.Add("fits"); return Task.CompletedTask; }, NullLogger.Instance);

            Assert.Equal(expected, steps);
        }

        [Fact]
        public async Task CopiedEngine_RefusesAnUnknownRunType()
        {
            // It must never fall back to a run that trades.
            Task Step() => throw new InvalidOperationException("a step ran");
            await Assert.ThrowsAsync<ArgumentException>(() => LocalJob.RunSteps("colect", Step, Step, Step, Step, Step, NullLogger.Instance));
        }

        [Fact]
        public async Task TickerPicks_AreReadFromTheDatabase()
        {
            // The runner and NGUInterface share the TickerPicks table.
            var connectionString = $"Data Source={Path.Combine(_dir, "picks.db")};Pooling=False";
            await SqliteDatabase.Initialize(connectionString, NullLogger.Instance, CancellationToken.None);
            var store = new SqliteTickerPickStore(connectionString);
            await store.Save(new[] { new NumbersGoUp.Utils.TickerPickEntry("MSFT", 5) });

            var picks = await new NumbersGoUp.Utils.StoreTickerPickProcessor(store, new LocalJobCancellation(CancellationToken.None), NullLogger<NumbersGoUp.Utils.StoreTickerPickProcessor>.Instance).GetTickers();

            Assert.Equal(("MSFT", 5.0), picks.Select(p => (p.Symbol, p.Score)).Single());
        }

        [Fact]
        public async Task SchwabStatus_WithoutAToken()
        {
            var status = new SchwabStatus(Config(), NullLoggerFactory.Instance);

            Assert.False(status.Token().Found);
            var check = await status.Check();
            Assert.False(check.Ok);
            Assert.Contains("No refresh token found", check.Output);
        }

        [Fact]
        public void SchwabStatus_ReportsTheTokensAge()
        {
            var path = Path.Combine(_dir, "refresh_token");
            File.WriteAllText(path, "x");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-6));

            var token = new SchwabStatus(Config(), NullLoggerFactory.Instance).Token();

            Assert.True(token.Found);
            Assert.True(token.ExpiresSoon);
            Assert.False(token.Expired);
            Assert.InRange(token.Remaining!.Value.TotalHours, 23, 25);
        }

        private sealed class HostEnvironment : IHostEnvironment
        {
            public string EnvironmentName { get; set; } = Environments.Production;
            public string ApplicationName { get; set; } = "NGUInterface.Tests";
            public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }

        private sealed class Capture : ILoggerProvider
        {
            private readonly ConcurrentQueue<(LogLevel, string)> _entries;
            public Capture(ConcurrentQueue<(LogLevel, string)> entries) => _entries = entries;
            public ILogger CreateLogger(string categoryName) => new Logger(_entries);
            public void Dispose() { }
            private sealed class Logger : ILogger
            {
                private readonly ConcurrentQueue<(LogLevel, string)> _entries;
                public Logger(ConcurrentQueue<(LogLevel, string)> entries) => _entries = entries;
                public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
                public bool IsEnabled(LogLevel logLevel) => true;
                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => _entries.Enqueue((logLevel, formatter(state, exception)));
            }
        }
    }
}
