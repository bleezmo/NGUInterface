using System.Text;
using System.Text.RegularExpressions;

namespace NGUInterface.Services
{
    /// <summary>One log entry, from a log file or from a run in progress.</summary>
    public sealed record LogEntry(DateTimeOffset Time, LogLevel Level, string Message, string? Detail = null)
    {
        /// <summary>The three-letter level used in the log files, e.g. INF.</summary>
        public string LevelCode => LogFormat.Code(Level);
    }

    /// <summary>
    /// The log file format of the NumbersGoUp runner and NGUInterface (Serilog.Extensions.Logging.File):
    /// <c>2026-12-16T10:20:25.7225493-08:00  [WRN] message</c>, with exception details on the lines that follow.
    /// </summary>
    public static partial class LogFormat
    {
        [GeneratedRegex(@"^(\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d+)?(?:Z|[+-]\d\d:\d\d))\s+(?:\S+\s+)?\[(VRB|DBG|INF|WRN|ERR|FTL)\]\s?(.*)$")]
        private static partial Regex LineRegex();

        public static string Code(LogLevel level) => level switch
        {
            LogLevel.Trace => "VRB",
            LogLevel.Debug => "DBG",
            LogLevel.Information => "INF",
            LogLevel.Warning => "WRN",
            LogLevel.Error => "ERR",
            LogLevel.Critical => "FTL",
            _ => "???"
        };

        private static LogLevel Level(string code) => code switch
        {
            "VRB" => LogLevel.Trace,
            "DBG" => LogLevel.Debug,
            "INF" => LogLevel.Information,
            "WRN" => LogLevel.Warning,
            "ERR" => LogLevel.Error,
            _ => LogLevel.Critical
        };

        // The log files don't record which component wrote a line, so framework output is recognised by its wording:
        // Entity Framework, HttpClient, the web host, ASP.NET Core requests and data protection.
        [GeneratedRegex(@"^(Executed DbCommand|Start processing HTTP request|Sending HTTP request|Received HTTP response headers|End processing HTTP request|" +
                        @"Hosting environment:|Content root path:|Application started\.|Application is shutting down|Now listening on:|" +
                        @"Request starting|Request finished|Executing endpoint|Executed endpoint|Sending file\.|" +
                        @"User profile is available|Creating key|Writing data to file|Overriding address)", RegexOptions.CultureInvariant)]
        private static partial Regex FrameworkRegex();

        /// <summary>Whether the entry is framework output rather than the application's own.</summary>
        public static bool IsFramework(LogEntry entry) => FrameworkRegex().IsMatch(entry.Message);

        public static bool IsDatabaseCommand(LogEntry entry) => entry.Message.StartsWith("Executed DbCommand", StringComparison.Ordinal);

        /// <summary>Parses log lines into entries. Lines before the first entry are ignored.</summary>
        public static IEnumerable<LogEntry> Parse(IEnumerable<string> lines)
        {
            LogEntry? current = null;
            StringBuilder? detail = null;
            foreach (var raw in lines)
            {
                var line = Clean(raw);
                var match = LineRegex().Match(line);
                if (match.Success && DateTimeOffset.TryParse(match.Groups[1].Value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var time))
                {
                    if (current != null) { yield return Finish(current, detail); }
                    current = new LogEntry(time, Level(match.Groups[2].Value), match.Groups[3].Value);
                    detail = null;
                }
                else if (current != null)
                {
                    (detail ??= new StringBuilder()).AppendLine(line);
                }
            }
            if (current != null) { yield return Finish(current, detail); }
        }

        private static LogEntry Finish(LogEntry entry, StringBuilder? detail) =>
            detail == null ? entry : entry with { Detail = detail.ToString().TrimEnd() };

        /// <summary>
        /// Replaces control characters and invalid text with '?'. Some logged Schwab error bodies are compressed binary.
        /// </summary>
        public static string Clean(string text)
        {
            if (text.All(c => c == '\t' || (!char.IsControl(c) && c != '\uFFFD'))) { return text; }
            var builder = new StringBuilder(text.Length);
            foreach (var c in text) { builder.Append(c == '\t' || (!char.IsControl(c) && c != '\uFFFD') ? c : '?'); }
            return builder.ToString();
        }
    }
}
