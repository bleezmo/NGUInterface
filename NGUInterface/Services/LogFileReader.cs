using Microsoft.Extensions.Options;

namespace NGUInterface.Services
{
    public sealed record LogFile(string Source, string Name, long Size, DateTime LastWrite);

    /// <summary>Which output to show.</summary>
    public enum LogOutput
    {
        /// <summary>The application's own messages, plus framework warnings and errors.</summary>
        Application,
        /// <summary>Everything except Entity Framework's "Executed DbCommand" entries, which can fill a log.</summary>
        AllButDatabase,
        Everything
    }

    public sealed record LogQuery(LogLevel MinLevel = LogLevel.Information, string? Search = null, int MaxEntries = 500, LogOutput Output = LogOutput.Application);

    public sealed record LogPage(IReadOnlyList<LogEntry> Entries, int Matched, int Total);

    /// <summary>Lists and reads the log files of the configured sources. Only files inside those folders can be read.</summary>
    public sealed class LogFileReader
    {
        private readonly IReadOnlyList<LogSourceOptions> _sources;

        public LogFileReader(IOptions<NguiOptions> options)
        {
            _sources = options.Value.LogSources.Where(s => !string.IsNullOrWhiteSpace(s.Name) && !string.IsNullOrWhiteSpace(s.Directory)).ToArray();
        }

        public IReadOnlyList<string> Sources => _sources.Select(s => s.Name).ToArray();

        public string? DirectoryOf(string source) => Find(source) is { } s ? NguiOptions.Resolve(s.Directory) : null;

        private LogSourceOptions? Find(string source) => _sources.FirstOrDefault(s => s.Name == source);

        /// <summary>The source's log files, newest first.</summary>
        public IReadOnlyList<LogFile> ListFiles(string source)
        {
            var options = Find(source);
            if (options == null) { return Array.Empty<LogFile>(); }
            var directory = new DirectoryInfo(NguiOptions.Resolve(options.Directory));
            if (!directory.Exists) { return Array.Empty<LogFile>(); }
            return directory.GetFiles(options.Pattern)
                .OrderByDescending(f => f.LastWriteTimeUtc).ThenByDescending(f => f.Name)
                .Select(f => new LogFile(source, f.Name, f.Length, f.LastWriteTime))
                .ToArray();
        }

        /// <summary>The last <see cref="LogQuery.MaxEntries"/> entries matching the query, oldest first.</summary>
        public async Task<LogPage> Read(string source, string fileName, LogQuery query, CancellationToken cancellationToken = default)
        {
            var path = PathOf(source, fileName);
            if (path == null) { return new LogPage(Array.Empty<LogEntry>(), 0, 0); }
            var lines = new List<string>();
            // The runner may be writing to the file right now.
            await using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream))
            {
                string? line;
                while ((line = await reader.ReadLineAsync(cancellationToken)) != null) { lines.Add(line); }
            }
            var entries = LogFormat.Parse(lines).ToList();
            var matched = entries.Where(e => Matches(e, query)).ToList();
            var page = matched.Skip(Math.Max(0, matched.Count - query.MaxEntries)).ToArray();
            return new LogPage(page, matched.Count, entries.Count);
        }

        public static bool Matches(LogEntry entry, LogQuery query) =>
            entry.Level >= query.MinLevel &&
            query.Output switch
            {
                LogOutput.Application => entry.Level >= LogLevel.Warning || !LogFormat.IsFramework(entry),
                LogOutput.AllButDatabase => !LogFormat.IsDatabaseCommand(entry),
                _ => true
            } &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             entry.Message.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
             (entry.Detail?.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ?? false));

        /// <summary>The full path of a file in the source's folder, or null if it isn't one.</summary>
        private string? PathOf(string source, string fileName)
        {
            var options = Find(source);
            if (options == null || string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName)) { return null; }
            var directory = NguiOptions.Resolve(options.Directory);
            var path = Path.Combine(directory, fileName);
            return File.Exists(path) && ListFiles(source).Any(f => f.Name == fileName) ? path : null;
        }
    }
}
