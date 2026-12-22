using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NGUInterface.Services;

namespace NGUInterface.Tests
{
    public class LogFormatTests
    {
        [Fact]
        public void ParsesEntriesWithLevelsAndDetailLines()
        {
            var entries = LogFormat.Parse(new[]
            {
                "2026-12-16T10:20:25.7225493-08:00  [WRN] Token expires soon (3fdc5399)",
                "2026-12-16T10:20:26.3142513-08:00  [ERR] Order failed",
                "System.Exception: boom",
                "   at Somewhere()",
                "2026-12-16T10:20:27.0000000-08:00  [INF] Done"
            }).ToList();

            Assert.Equal(3, entries.Count);
            Assert.Equal((LogLevel.Warning, "Token expires soon (3fdc5399)"), (entries[0].Level, entries[0].Message));
            Assert.Equal(new DateTimeOffset(2026, 12, 16, 10, 20, 25, TimeSpan.FromHours(-8)).AddTicks(7225493), entries[0].Time);
            Assert.Equal("System.Exception: boom" + Environment.NewLine + "   at Somewhere()", entries[1].Detail);
            Assert.Null(entries[2].Detail);
        }

        [Theory]
        [InlineData("VRB", LogLevel.Trace)]
        [InlineData("DBG", LogLevel.Debug)]
        [InlineData("INF", LogLevel.Information)]
        [InlineData("WRN", LogLevel.Warning)]
        [InlineData("ERR", LogLevel.Error)]
        [InlineData("FTL", LogLevel.Critical)]
        public void ReadsEveryLevel(string code, LogLevel level)
        {
            var entry = Assert.Single(LogFormat.Parse(new[] { $"2026-12-16T10:20:25Z [{code}] x" }));
            Assert.Equal(level, entry.Level);
            Assert.Equal(code, entry.LevelCode);
        }

        [Fact]
        public void ReadsLinesWithARequestId()
        {
            // Entries logged while handling a web request carry its id.
            var entry = Assert.Single(LogFormat.Parse(new[] { "2026-12-16T16:04:55.8949749-08:00 0HNQRQ5GQJK62:00000001 [INF] NGUInterface starting a collect run" }));
            Assert.Equal("NGUInterface starting a collect run", entry.Message);
        }

        [Fact]
        public void IgnoresLinesBeforeTheFirstEntry()
        {
            Assert.Single(LogFormat.Parse(new[] { "partial line from a rotated file", "2026-12-16T10:20:25Z [INF] x" }));
        }

        [Fact]
        public void ReplacesBinaryGarbageWithQuestionMarks()
        {
            // Some logged Schwab error bodies are gzip bytes.
            var entry = Assert.Single(LogFormat.Parse(new[] { "2026-12-16T10:20:25Z [ERR] 400 Bad Request: \u001f\u008b\b\u0000\uFFFDok" }));
            Assert.Equal("400 Bad Request: ?????ok", entry.Message);
        }
    }

    public sealed class LogFileReaderTests : IDisposable
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-logs-").FullName;
        private readonly LogFileReader _reader;

        public LogFileReaderTests()
        {
            _reader = new LogFileReader(Options.Create(new NguiOptions
            {
                LogSources = { new LogSourceOptions { Name = "Runner", Directory = _dir, Pattern = "NumbersGoUp-*.log" } }
            }));
        }

        public void Dispose() => Directory.Delete(_dir, true);

        private string Write(string name, params string[] lines)
        {
            var path = Path.Combine(_dir, name);
            File.WriteAllLines(path, lines);
            return path;
        }

        private static string Line(int second, string level, string message) => $"2026-12-16T10:20:{second:00}-08:00  [{level}] {message}";

        [Fact]
        public void ListsMatchingFilesNewestFirst()
        {
            File.SetLastWriteTime(Write("NumbersGoUp-20261215.log", Line(1, "INF", "a")), new DateTime(2026, 12, 15));
            File.SetLastWriteTime(Write("NumbersGoUp-20261216.log", Line(1, "INF", "a")), new DateTime(2026, 12, 16));
            Write("other.txt", "x");

            Assert.Equal(new[] { "NumbersGoUp-20261216.log", "NumbersGoUp-20261215.log" }, _reader.ListFiles("Runner").Select(f => f.Name));
            Assert.Empty(_reader.ListFiles("Unknown"));
        }

        [Fact]
        public async Task FiltersByLevelAndSearch_AndKeepsTheLastEntries()
        {
            Write("NumbersGoUp-20261216.log",
                Line(1, "DBG", "debug"), Line(2, "INF", "Collected history for 145 tickers"), Line(3, "WRN", "slow"),
                Line(4, "ERR", "Order failed for MSFT"), Line(5, "INF", "Bought MSFT"), Line(6, "ERR", "Order failed for AAPL"));

            var warnings = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery(LogLevel.Warning));
            Assert.Equal(new[] { "slow", "Order failed for MSFT", "Order failed for AAPL" }, warnings.Entries.Select(e => e.Message));
            Assert.Equal(6, warnings.Total);

            var msft = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery(LogLevel.Information, "msft"));
            Assert.Equal(new[] { "Order failed for MSFT", "Bought MSFT" }, msft.Entries.Select(e => e.Message));

            var last = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery(LogLevel.Debug, null, 2));
            Assert.Equal(new[] { "Bought MSFT", "Order failed for AAPL" }, last.Entries.Select(e => e.Message));
            Assert.Equal(6, last.Matched);
        }

        // Real lines from the runner's and NGUI's logs.
        private static readonly string[] MixedLog =
        {
            Line(1, "INF", "Now listening on: \"http://127.0.0.1:5280\" (d826f4b8)"),
            Line(2, "INF", "Starting local collect run (5a1a5e)"),
            Line(3, "INF", "Executed DbCommand (\"0\"ms) [Parameters=[]], CommandType='Text', CommandTimeout='120']"),
            "SELECT 1",
            Line(4, "INF", "Start processing HTTP request \"GET\" \"https://api.schwabapi.com/marketdata/v1/pricehistory?*\" (338f1c77)"),
            Line(5, "INF", "Sending HTTP request \"GET\" \"https://api.schwabapi.com/marketdata/v1/pricehistory?*\" (2e7ac211)"),
            Line(6, "INF", "Received HTTP response headers after 213.2839ms - 200 (f0742c1f)"),
            Line(7, "INF", "End processing HTTP request after 224.376ms - 200 (7656b38e)"),
            Line(8, "INF", "Collected history for 147 tickers (fc758941)"),
            Line(9, "WRN", "The WebRootPath was not found: \"C:\\NGUI\\wwwroot\". Static files may be unavailable. (f7c88c53)"),
            Line(10, "ERR", "Failed executing DbCommand (\"5\"ms) [Parameters=[]]"),
            Line(11, "INF", "Application is shutting down... (90f52c38)"),
        };

        [Fact]
        public async Task ApplicationOnly_HidesFrameworkOutputButKeepsItsWarningsAndErrors()
        {
            Write("NumbersGoUp-20261216.log", MixedLog);

            var app = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery());

            Assert.Equal(new[]
            {
                "Starting local collect run (5a1a5e)",
                "Collected history for 147 tickers (fc758941)",
                "The WebRootPath was not found: \"C:\\NGUI\\wwwroot\". Static files may be unavailable. (f7c88c53)",
                "Failed executing DbCommand (\"5\"ms) [Parameters=[]]",
            }, app.Entries.Select(e => e.Message));
        }

        [Fact]
        public async Task AllButDatabase_HidesOnlyDatabaseCommands()
        {
            Write("NumbersGoUp-20261216.log", MixedLog);

            var read = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery(Output: LogOutput.AllButDatabase));

            Assert.Equal(10, read.Entries.Count);
            Assert.DoesNotContain(read.Entries, e => e.Message.StartsWith("Executed DbCommand"));
        }

        [Fact]
        public async Task Everything_ShowsEverything()
        {
            Write("NumbersGoUp-20261216.log", MixedLog);

            var read = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery(Output: LogOutput.Everything));

            Assert.Equal(11, read.Entries.Count);
        }

        [Theory]
        [InlineData("Request starting \"HTTP/1.1\" \"GET\" \"http\"://\"127.0.0.1:5280\"\"\"/\"\"\" - null null (ca22a1cb)", true)]
        [InlineData("Executing endpoint '\"Microsoft.AspNetCore.Routing.RouteEndpoint\"' (500cc934)", true)]
        [InlineData("User profile is available. Using '\"C:\\Users\\me\\AppData\\Local\\ASP.NET\\DataProtection-Keys\"' as key repository (7ac5e29c)", true)]
        [InlineData("Hosting environment: \"Production\" (bc5a1a4e)", true)]
        [InlineData("Schwab sign-in started; listening on \"https://127.0.0.1/schwabauth\" (3f1fe0)", false)]
        [InlineData("Error retrieving access token. 400 Bad Request", false)]
        [InlineData("NGUInterface starting a \"collect\" run (1)", false)]
        public void RecognisesFrameworkOutput(string message, bool framework)
        {
            Assert.Equal(framework, LogFormat.IsFramework(new LogEntry(DateTimeOffset.Now, LogLevel.Information, message)));
        }

        [Fact]
        public async Task SearchIncludesExceptionDetails()
        {
            Write("NumbersGoUp-20261216.log", Line(1, "ERR", "Run failed"), "System.Net.Http.HttpRequestException: 401 Unauthorized");

            var found = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery(LogLevel.Information, "unauthorized"));

            Assert.Single(found.Entries);
        }

        [Fact]
        public async Task ReadsAFileThatIsStillBeingWritten()
        {
            var path = Write("NumbersGoUp-20261216.log", Line(1, "INF", "started"));
            await using var writer = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);

            var read = await _reader.Read("Runner", "NumbersGoUp-20261216.log", new LogQuery());

            Assert.Single(read.Entries);
        }

        [Theory]
        [InlineData("..\\secrets.log")]
        [InlineData("../secrets.log")]
        [InlineData("C:\\Windows\\win.ini")]
        [InlineData("other.txt")]          // in the folder, but not a log file of this source
        [InlineData("NumbersGoUp-missing.log")]
        public async Task OnlyReadsThisSourcesLogFiles(string fileName)
        {
            Write("other.txt", Line(1, "INF", "not a log"));
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(_dir)!, "secrets.log"), Line(1, "INF", "secret"));

            var read = await _reader.Read("Runner", fileName, new LogQuery());

            Assert.Empty(read.Entries);
        }
    }
}
