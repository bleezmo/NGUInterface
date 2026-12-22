using Microsoft.Extensions.Options;
using NumbersGoUp.Local;
using System.Diagnostics;

namespace NGUInterface.Services
{
    /// <summary>Runs a collect/trade job. Separate from <see cref="RunManager"/> so tests never touch Schwab.</summary>
    public interface IJobRunner
    {
        bool TradingEnabled { get; }
        Task<RunOutcome> Run(string runType, CancellationToken cancellationToken);
    }

    /// <summary>Whether the scheduled NumbersGoUp runner is running.</summary>
    public interface IRunnerProcessCheck
    {
        bool IsRunning();
    }

    public sealed class RunnerProcessCheck : IRunnerProcessCheck
    {
        private readonly string _processName;
        public RunnerProcessCheck(IOptions<NguiOptions> options) => _processName = options.Value.RunnerProcessName;
        public bool IsRunning()
        {
            var processes = Process.GetProcessesByName(_processName);
            foreach (var process in processes) { process.Dispose(); }
            return processes.Length > 0;
        }
    }

    /// <summary>The engine's <see cref="LocalJob"/>, configured like the scheduled runner but logging through NGUInterface.</summary>
    public sealed class LocalJobRunner : IJobRunner
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly ILoggerFactory _loggerFactory;
        private readonly LocalRunnerOptions _options;

        public LocalJobRunner(IConfiguration configuration, IHostEnvironment environment, ILoggerFactory loggerFactory)
        {
            _configuration = configuration;
            _environment = environment;
            _loggerFactory = loggerFactory;
            _options = LocalRunnerOptions.FromConfiguration(configuration);
        }

        public bool TradingEnabled => _options.EnableTrading;

        public async Task<RunOutcome> Run(string runType, CancellationToken cancellationToken)
        {
            var connectionString = SqliteDatabase.GetConnectionString(_configuration);
            await SqliteDatabase.Initialize(connectionString, _loggerFactory.CreateLogger("NumbersGoUp.Local.SqliteDatabase"), cancellationToken);
            var job = new LocalJob(_configuration, _environment, _loggerFactory, _options, connectionString);
            return await job.Run(runType, cancellationToken);
        }
    }

    public enum StartResult { Started, AlreadyRunning, RunnerBusy, TradingDisabled, UnknownRunType }

    /// <summary>A run started from NGUInterface.</summary>
    public sealed class RunState
    {
        private readonly List<LogEntry> _entries = new();
        private readonly int _maxEntries;

        internal RunState(string runType, DateTimeOffset started, int maxEntries)
        {
            RunType = runType;
            Started = started;
            _maxEntries = maxEntries;
        }

        public string RunType { get; }
        public DateTimeOffset Started { get; }
        public DateTimeOffset? Finished { get; internal set; }
        public RunOutcome? Outcome { get; internal set; }
        public bool CancelRequested { get; internal set; }
        public bool IsRunning => Outcome == null;
        public int Warnings { get; private set; }
        public int Errors { get; private set; }
        /// <summary>Entries dropped from the start of a very long run (they are still in the log file).</summary>
        public int Dropped { get; private set; }

        public IReadOnlyList<LogEntry> Entries { get { lock (_entries) { return _entries.ToArray(); } } }

        internal void Add(LogEntry entry)
        {
            lock (_entries)
            {
                if (entry.Level == LogLevel.Warning) { Warnings++; }
                if (entry.Level >= LogLevel.Error) { Errors++; }
                _entries.Add(entry);
                if (_entries.Count > _maxEntries) { _entries.RemoveAt(0); Dropped++; }
            }
        }
    }

    /// <summary>Starts runs one at a time and keeps the current and recent ones.</summary>
    public sealed class RunManager
    {
        public static readonly IReadOnlyList<string> RunTypesWithTrading = new[] { RunTypes.RUN_BOTH, RunTypes.TRADE_RUN };
        private static readonly string[] Known = { RunTypes.DATA_COLLECT_RUN, RunTypes.RUN_BOTH, RunTypes.TRADE_RUN };

        private readonly IJobRunner _runner;
        private readonly IRunnerProcessCheck _processCheck;
        private readonly TimeProvider _clock;
        private readonly ILogger<RunManager> _logger;
        private readonly int _maxEntries;
        private readonly object _lock = new();
        private readonly List<RunState> _history = new();
        private CancellationTokenSource? _cancellation;
        private Task _task = Task.CompletedTask;

        public RunManager(IJobRunner runner, IRunnerProcessCheck processCheck, IOptions<NguiOptions> options, ILogger<RunManager> logger, TimeProvider? clock = null)
        {
            _runner = runner;
            _processCheck = processCheck;
            _logger = logger;
            _clock = clock ?? TimeProvider.System;
            _maxEntries = options.Value.MaxLiveEntries;
        }

        /// <summary>Raised when a run starts, logs something, or ends. May be raised on any thread.</summary>
        public event Action? Changed;

        public RunState? Current { get { lock (_lock) { return _history.FirstOrDefault(r => r.IsRunning); } } }

        /// <summary>Runs started since NGUInterface started, newest first.</summary>
        public IReadOnlyList<RunState> History { get { lock (_lock) { return _history.ToArray(); } } }

        public bool TradingEnabled => _runner.TradingEnabled;

        public bool RunnerIsRunning() => _processCheck.IsRunning();

        /// <summary>The task of the latest run, for tests and shutdown.</summary>
        internal Task Completion { get { lock (_lock) { return _task; } } }

        public StartResult TryStart(string runType)
        {
            if (!Known.Contains(runType)) { return StartResult.UnknownRunType; }
            if (RunTypesWithTrading.Contains(runType) && !_runner.TradingEnabled) { return StartResult.TradingDisabled; }
            RunState run;
            lock (_lock)
            {
                if (_history.Any(r => r.IsRunning)) { return StartResult.AlreadyRunning; }
                if (_processCheck.IsRunning()) { return StartResult.RunnerBusy; }
                run = new RunState(runType, _clock.GetLocalNow(), _maxEntries);
                _history.Insert(0, run);
                if (_history.Count > 20) { _history.RemoveAt(_history.Count - 1); }
                _cancellation = new CancellationTokenSource();
                var token = _cancellation.Token;
                _task = Task.Run(() => Execute(run, token));
            }
            Raise();
            return StartResult.Started;
        }

        public void Cancel()
        {
            lock (_lock)
            {
                var run = _history.FirstOrDefault(r => r.IsRunning);
                if (run == null) { return; }
                run.CancelRequested = true;
                _cancellation?.Cancel();
            }
            Raise();
        }

        private async Task Execute(RunState run, CancellationToken token)
        {
            RunOutcome outcome;
            try
            {
                _logger.LogInformation("NGUInterface starting a {RunType} run", run.RunType);
                outcome = await _runner.Run(run.RunType, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                outcome = RunOutcome.Cancelled;
            }
            catch (Exception e)
            {
                _logger.LogError(e, "NGUInterface {RunType} run failed to start", run.RunType);
                outcome = RunOutcome.Failed;
            }
            lock (_lock)
            {
                run.Finished = _clock.GetLocalNow();
                run.Outcome = outcome;
            }
            _logger.LogInformation("NGUInterface {RunType} run ended: {Outcome}", run.RunType, outcome);
            Raise();
        }

        /// <summary>Called by <see cref="RunLogProvider"/> for each entry logged while a run is in progress.</summary>
        internal void Capture(LogEntry entry)
        {
            var run = Current;
            if (run == null) { return; }
            run.Add(entry);
            Raise();
        }

        private void Raise()
        {
            try { Changed?.Invoke(); }
            catch (Exception) { /* a page that went away; never let it break a run */ }
        }
    }
}
