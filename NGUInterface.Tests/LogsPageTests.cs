using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NGUInterface.Components.Pages;
using NGUInterface.Services;

namespace NGUInterface.Tests
{
    /// <summary>The Logs page over temporary log files.</summary>
    public sealed class LogsPageTests : BunitContext
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-logspage-").FullName;

        public LogsPageTests()
        {
            Services.AddSingleton(new LogFileReader(Options.Create(new NguiOptions
            {
                LogSources =
                {
                    new LogSourceOptions { Name = "Runner", Directory = _dir, Pattern = "NumbersGoUp-*.log" },
                    new LogSourceOptions { Name = "NGUI", Directory = _dir, Pattern = "NGUI-*.log" }
                }
            })));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            Directory.Delete(_dir, true);
        }

        private static string Line(int second, string level, string message) => $"2026-12-16T10:20:{second:00}-08:00  [{level}] {message}";
        private void Write(string name, int day, params string[] lines)
        {
            var path = Path.Combine(_dir, name);
            File.WriteAllLines(path, lines);
            File.SetLastWriteTime(path, new DateTime(2026, 12, day));
        }
        private void WriteRunnerLogs()
        {
            Write("NumbersGoUp-20261215.log", 15, Line(1, "INF", "Yesterday"));
            Write("NumbersGoUp-20261216.log", 16, Line(1, "INF", "Collected history"), Line(2, "DBG", "Too detailed"), Line(3, "WRN", "Token expires soon"), Line(4, "ERR", "Order failed for MSFT"), "System.Exception: boom");
        }

        private static string[] Messages(IRenderedComponent<Logs> page) => page.FindAll(".entry .message").Select(m => m.FirstChild!.TextContent.Trim()).ToArray();
        private static IElement Select(IRenderedComponent<Logs> page, string label) => page.Find($"select[aria-label='{label}']");
        private IRenderedComponent<Logs> Open(params string[] expected)
        {
            var page = Render<Logs>();
            Shows(page, expected);
            return page;
        }
        private static void Shows(IRenderedComponent<Logs> page, params string[] expected) => page.WaitForAssertion(() => Assert.Equal(expected, Messages(page)));

        [Fact]
        public void ShowsTheNewestFile_NewestEntryFirst_WithLevelsAndDetails()
        {
            WriteRunnerLogs();

            var page = Open("Order failed for MSFT", "Token expires soon", "Collected history");

            Assert.Equal(new[] { "err", "wrn", "inf" }, page.FindAll(".entry").Select(e => e.ClassList.Last()));
            Assert.Equal("System.Exception: boom", page.Find(".entry details pre").TextContent);
        }

        [Fact]
        public void AnotherFile_CanBeChosen()
        {
            WriteRunnerLogs();
            var page = Open("Order failed for MSFT", "Token expires soon", "Collected history");

            Select(page, "Log file").Change("NumbersGoUp-20261215.log");

            Shows(page, "Yesterday");
        }

        [Fact]
        public void LevelAndSearch_NarrowTheEntries()
        {
            WriteRunnerLogs();
            var page = Open("Order failed for MSFT", "Token expires soon", "Collected history");

            Select(page, "Minimum level").Change("Warning");
            Shows(page, "Order failed for MSFT", "Token expires soon");

            page.Find("input[type=search]").Input("token");
            Shows(page, "Token expires soon");

            page.Find("input[type=search]").Input("nothing like this");
            page.WaitForAssertion(() => Assert.Contains("No entries match.", page.Markup));
        }

        [Fact]
        public void AnotherSource_ShowsItsOwnFiles_AndSaysWhenThereAreNone()
        {
            WriteRunnerLogs();
            var page = Open("Order failed for MSFT", "Token expires soon", "Collected history");

            Select(page, "Log source").Change("NGUI");
            page.WaitForAssertion(() => Assert.Contains($"No log files in {_dir}", page.Markup));

            Write("NGUI-20261216.log", 16, Line(1, "INF", "NGUInterface started"));
            page.FindAll("button").Single(b => b.TextContent == "Refresh").Click();
            Shows(page, "NGUInterface started");
        }

        [Fact]
        public void Refresh_ShowsNewEntries()
        {
            WriteRunnerLogs();
            var page = Open("Order failed for MSFT", "Token expires soon", "Collected history");

            File.AppendAllLines(Path.Combine(_dir, "NumbersGoUp-20261216.log"), [Line(9, "INF", "Trades Completed")]);
            page.FindAll("button").Single(b => b.TextContent == "Refresh").Click();

            Shows(page, "Trades Completed", "Order failed for MSFT", "Token expires soon", "Collected history");
        }
    }
}
