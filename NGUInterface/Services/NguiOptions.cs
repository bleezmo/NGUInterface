namespace NGUInterface.Services
{
    /// <summary>Settings from the "NGUI" configuration section.</summary>
    public sealed class NguiOptions
    {
        public const string SECTION = "NGUI";

        /// <summary>Log folders to show. Relative paths are relative to the app folder.</summary>
        public List<LogSourceOptions> LogSources { get; set; } = new();

        /// <summary>Folder NGUInterface writes its own run logs to. Relative paths are relative to the app folder.</summary>
        public string LogDirectory { get; set; } = "Logs";

        /// <summary>
        /// Process name of the scheduled NumbersGoUp runner. NGUInterface won't start a run while it is running,
        /// because both work on the same database and Schwab account.
        /// </summary>
        public string RunnerProcessName { get; set; } = "NumbersGoUp";

        /// <summary>Show the Projection page, which can also change how much cash live holds. Off by default.</summary>
        public bool ShowProjection { get; set; }

        /// <summary>Entries kept in memory for the run in progress.</summary>
        public int MaxLiveEntries { get; set; } = 5000;

        public static string Resolve(string path) => Path.GetFullPath(Environment.ExpandEnvironmentVariables(path), AppContext.BaseDirectory);
    }

    public sealed class LogSourceOptions
    {
        public string Name { get; set; } = "";
        public string Directory { get; set; } = "";
        public string Pattern { get; set; } = "*.log";
    }
}
