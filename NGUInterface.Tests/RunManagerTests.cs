using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NGUInterface.Services;
using NumbersGoUp.Local;

namespace NGUInterface.Tests
{
    /// <summary>The run manager with a fake engine: nothing here talks to Schwab or places orders.</summary>
    public sealed class RunManagerTests
    {
        private sealed class FakeRunner : IJobRunner
        {
            public bool TradingEnabled { get; set; } = true;
            public TaskCompletionSource<RunOutcome> Result { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public Exception? Throw { get; set; }
            public List<string> Started { get; } = new();
            public CancellationToken Token { get; private set; }
            public Action? DuringRun { get; set; }

            public async Task<RunOutcome> Run(string runType, CancellationToken cancellationToken)
            {
                Started.Add(runType);
                Token = cancellationToken;
                DuringRun?.Invoke();
                if (Throw != null) { throw Throw; }
                using var registration = cancellationToken.Register(() => Result.TrySetCanceled(cancellationToken));
                return await Result.Task;
            }

            public void Finish(RunOutcome outcome) => Result.TrySetResult(outcome);
        }

        private sealed class FakeProcessCheck : IRunnerProcessCheck
        {
            public bool Running { get; set; }
            public bool IsRunning() => Running;
        }

        private readonly FakeRunner _runner = new();
        private readonly FakeProcessCheck _process = new();
        private readonly RunManager _manager;
        private int _changes;

        public RunManagerTests()
        {
            _manager = new RunManager(_runner, _process, Options.Create(new NguiOptions { MaxLiveEntries = 3 }), NullLogger<RunManager>.Instance);
            _manager.Changed += () => Interlocked.Increment(ref _changes);
        }

        private static LogEntry Entry(LogLevel level, string message = "x") => new(DateTimeOffset.Now, level, message);

        [Fact]
        public async Task StartsARunAndRecordsItsOutcome()
        {
            Assert.Equal(StartResult.Started, _manager.TryStart(RunTypes.DATA_COLLECT_RUN));
            var run = _manager.Current!;
            Assert.True(run.IsRunning);

            _runner.Finish(RunOutcome.Succeeded);
            await _manager.Completion;

            Assert.Null(_manager.Current);
            Assert.Equal(RunOutcome.Succeeded, run.Outcome);
            Assert.NotNull(run.Finished);
            Assert.Equal(new[] { "collect" }, _runner.Started);
            Assert.True(_changes >= 2);
        }

        [Fact]
        public async Task OnlyOneRunAtATime()
        {
            _manager.TryStart(RunTypes.DATA_COLLECT_RUN);

            Assert.Equal(StartResult.AlreadyRunning, _manager.TryStart(RunTypes.RUN_BOTH));

            _runner.Finish(RunOutcome.Succeeded);
            await _manager.Completion;
            Assert.Single(_runner.Started);
        }

        [Fact]
        public void WontStartWhileTheScheduledRunnerIsRunning()
        {
            _process.Running = true;

            Assert.Equal(StartResult.RunnerBusy, _manager.TryStart(RunTypes.DATA_COLLECT_RUN));
            Assert.Empty(_runner.Started);
            Assert.Empty(_manager.History);
        }

        [Theory]
        [InlineData(RunTypes.RUN_BOTH)]
        [InlineData(RunTypes.TRADE_RUN)]
        public void TradingRuns_RequireTradingToBeEnabled(string runType)
        {
            _runner.TradingEnabled = false;

            Assert.Equal(StartResult.TradingDisabled, _manager.TryStart(runType));
            Assert.Empty(_runner.Started);
        }

        [Fact]
        public async Task CollectingWorksWithTradingDisabled()
        {
            _runner.TradingEnabled = false;

            Assert.Equal(StartResult.Started, _manager.TryStart(RunTypes.DATA_COLLECT_RUN));
            _runner.Finish(RunOutcome.Succeeded);
            await _manager.Completion;
        }

        [Theory]
        [InlineData(RunTypes.BOOTSTRAP_RUN)] // rebuilds the database; only from the command line
        [InlineData("auth")]
        [InlineData("")]
        public void OtherRunTypes_AreRefused(string runType)
        {
            Assert.Equal(StartResult.UnknownRunType, _manager.TryStart(runType));
            Assert.Empty(_runner.Started);
        }

        [Fact]
        public async Task Cancel_StopsTheRun()
        {
            _manager.TryStart(RunTypes.RUN_BOTH);
            var run = _manager.Current!;

            _manager.Cancel();
            await _manager.Completion;

            Assert.True(run.CancelRequested);
            Assert.True(_runner.Token.IsCancellationRequested);
            Assert.Equal(RunOutcome.Cancelled, run.Outcome);
        }

        [Fact]
        public async Task ARunThatThrows_IsRecordedAsFailed()
        {
            _runner.Throw = new InvalidOperationException("database locked");

            _manager.TryStart(RunTypes.DATA_COLLECT_RUN);
            await _manager.Completion;

            Assert.Equal(RunOutcome.Failed, _manager.History[0].Outcome);
            Assert.Equal(StartResult.Started, _manager.TryStart(RunTypes.DATA_COLLECT_RUN)); // can run again
        }

        [Fact]
        public async Task CapturesEntriesOnlyWhileARunIsInProgress_AndCountsProblems()
        {
            _manager.Capture(Entry(LogLevel.Error, "before"));
            _manager.TryStart(RunTypes.DATA_COLLECT_RUN);
            _manager.Capture(Entry(LogLevel.Warning));
            _manager.Capture(Entry(LogLevel.Error));
            _manager.Capture(Entry(LogLevel.Critical));
            _runner.Finish(RunOutcome.Succeeded);
            await _manager.Completion;
            _manager.Capture(Entry(LogLevel.Error, "after"));

            var run = _manager.History[0];
            Assert.Equal(3, run.Entries.Count);
            Assert.Equal((1, 2), (run.Warnings, run.Errors));
        }

        [Fact]
        public async Task KeepsOnlyTheNewestEntriesOfALongRun()
        {
            _manager.TryStart(RunTypes.DATA_COLLECT_RUN);
            for (var i = 1; i <= 5; i++) { _manager.Capture(Entry(LogLevel.Information, $"{i}")); }
            _runner.Finish(RunOutcome.Succeeded);
            await _manager.Completion;

            var run = _manager.History[0];
            Assert.Equal(new[] { "3", "4", "5" }, run.Entries.Select(e => e.Message));
            Assert.Equal(2, run.Dropped);
        }

        [Fact]
        public async Task KeepsTheLastTwentyRuns()
        {
            for (var i = 0; i < 22; i++)
            {
                _manager.TryStart(RunTypes.DATA_COLLECT_RUN);
                _runner.Finish(RunOutcome.Succeeded);
                await _manager.Completion;
                typeof(FakeRunner).GetProperty(nameof(FakeRunner.Result))!.SetValue(_runner, new TaskCompletionSource<RunOutcome>(TaskCreationOptions.RunContinuationsAsynchronously));
            }

            Assert.Equal(20, _manager.History.Count);
        }

        [Fact]
        public async Task RunLogProvider_SendsEngineLogsToTheRun()
        {
            var services = new ServiceCollection();
            services.AddSingleton(_manager);
            using var provider = new RunLogProvider(services.BuildServiceProvider());
            _manager.TryStart(RunTypes.DATA_COLLECT_RUN);

            provider.CreateLogger("NumbersGoUp.Services.DataService").LogInformation("Collected history for 145 tickers");
            provider.CreateLogger("NumbersGoUp.Services.TraderService").LogDebug("too detailed");
            provider.CreateLogger("Microsoft.AspNetCore.Hosting").LogWarning("not the engine");
            provider.CreateLogger("NumbersGoUp.Local.LocalJob").LogError(new Exception("boom"), "Local both run failed");
            _runner.Finish(RunOutcome.Succeeded);
            await _manager.Completion;

            var entries = _manager.History[0].Entries;
            Assert.Equal(new[] { "Collected history for 145 tickers", "Local both run failed" }, entries.Select(e => e.Message));
            Assert.Contains("boom", entries[1].Detail);
        }
    }
}
