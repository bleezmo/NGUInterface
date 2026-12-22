namespace NGUInterface.Services
{
    /// <summary>
    /// Sends log entries from the engine (categories starting with "NumbersGoUp") and NGUInterface's own run messages
    /// to the run in progress, so the page can show them live. Entries are also written to the log file as usual.
    /// </summary>
    public sealed class RunLogProvider : ILoggerProvider
    {
        private readonly IServiceProvider _services;
        private RunManager? _manager;

        public RunLogProvider(IServiceProvider services) => _services = services;

        // Resolved lazily: RunManager itself logs, so it can't be created before the logging system.
        private RunManager Manager => _manager ??= _services.GetRequiredService<RunManager>();

        public ILogger CreateLogger(string categoryName) =>
            categoryName.StartsWith("NumbersGoUp", StringComparison.Ordinal) || categoryName == typeof(RunManager).FullName
                ? new RunLogger(this)
                : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public void Dispose() { }

        private sealed class RunLogger : ILogger
        {
            private readonly RunLogProvider _provider;
            public RunLogger(RunLogProvider provider) => _provider = provider;
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information && logLevel != LogLevel.None;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel)) { return; }
                _provider.Manager.Capture(new LogEntry(DateTimeOffset.Now, logLevel, LogFormat.Clean(formatter(state, exception)), exception == null ? null : LogFormat.Clean(exception.ToString())));
            }
        }
    }
}
