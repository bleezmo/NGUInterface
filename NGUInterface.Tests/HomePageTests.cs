using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NGUInterface.Components.Pages;
using NGUInterface.Services;
using NumbersGoUp.Local;
using NumbersGoUpBase.Utils;

namespace NGUInterface.Tests
{
    /// <summary>The Run page, rendered with a fake engine: clicking a trade button here can't place orders.</summary>
    public sealed class HomePageTests : BunitContext
    {
        private sealed class FakeRunner : IJobRunner
        {
            public bool TradingEnabled { get; set; } = true;
            public List<string> Started { get; } = new();
            public TaskCompletionSource<RunOutcome> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public async Task<RunOutcome> Run(string runType, CancellationToken cancellationToken)
            {
                Started.Add(runType);
                using var registration = cancellationToken.Register(() => Result.TrySetCanceled(cancellationToken));
                return await Result.Task;
            }
        }

        private sealed class FakeProcessCheck : IRunnerProcessCheck
        {
            public bool Running { get; set; }
            public bool IsRunning() => Running;
        }

        private readonly FakeRunner _runner = new();
        private readonly FakeProcessCheck _process = new();
        private readonly RunManager _manager;
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-page-").FullName;
        private readonly IConfigurationRoot _config;
        private string SettingsFile => Path.Combine(_dir, "live_settings.json");

        public HomePageTests()
        {
            _manager = new RunManager(_runner, _process, Options.Create(new NguiOptions()), NullLogger<RunManager>.Instance);
            var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["SchwabRefreshTokenFile"] = Path.Combine(_dir, "refresh_token"), [LiveSettings.FILE_KEY] = SettingsFile, ["MinuteBars:DailyDownload"] = "true" });
            var config = _config = settings.AddLiveSettings(settings.Build()).Build();
            Services.AddSingleton(_manager);
            Services.AddSingleton(new SchwabStatus(config, NullLoggerFactory.Instance));
            Services.AddSingleton(new MinuteBarSwitch(config, NullLogger<MinuteBarSwitch>.Instance));
            // No Schwab settings, so starting a sign-in fails before it listens.
            Services.AddSingleton(new SchwabSignIn(config, new SchwabTokenExchange(config), NullLogger<SchwabSignIn>.Instance));
        }

        protected override void Dispose(bool disposing)
        {
            _manager.Cancel();
            base.Dispose(disposing);
            Directory.Delete(_dir, true);
        }

        private static IElement Button(IRenderedComponent<Home> page, string text) => page.FindAll("button").Single(b => b.TextContent.Trim() == text);

        [Fact]
        public void CollectData_StartsRightAway()
        {
            var page = Render<Home>();

            Button(page, "Collect data").Click();

            Assert.Equal(new[] { RunTypes.DATA_COLLECT_RUN }, WaitForStart());
            page.WaitForAssertion(() => Assert.Contains("Running", page.Find(".run-head").TextContent));
        }

        [Theory]
        [InlineData("Collect and trade", RunTypes.RUN_BOTH)]
        [InlineData("Trade only", RunTypes.TRADE_RUN)]
        public void TradeButtons_AskForConfirmationFirst(string button, string runType)
        {
            var page = Render<Home>();

            Button(page, button).Click();

            Assert.Empty(_runner.Started);
            Assert.Contains("places real orders in your Schwab account", page.Find(".confirm").TextContent);

            Button(page, "Place orders").Click();

            Assert.Equal(new[] { runType }, WaitForStart());
            Assert.Empty(page.FindAll(".confirm"));
        }

        [Fact]
        public void CancellingTheConfirmation_StartsNothing()
        {
            var page = Render<Home>();

            Button(page, "Collect and trade").Click();
            page.Find(".confirm button.secondary").Click();

            Assert.Empty(page.FindAll(".confirm"));
            Assert.Empty(_runner.Started);
            Assert.Null(_manager.Current);
        }

        [Fact]
        public void WithTradingDisabled_TradeButtonsAreDisabled()
        {
            _runner.TradingEnabled = false;

            var page = Render<Home>();

            Assert.True(Button(page, "Collect and trade").HasAttribute("disabled"));
            Assert.True(Button(page, "Trade only").HasAttribute("disabled"));
            Assert.False(Button(page, "Collect data").HasAttribute("disabled"));
            Assert.Contains("Trading is turned off", page.Markup);
        }

        [Fact]
        public void WhileTheScheduledRunnerRuns_NothingCanStart()
        {
            _process.Running = true;

            var page = Render<Home>();

            Assert.All(new[] { "Collect data", "Collect and trade", "Trade only" }, b => Assert.True(Button(page, b).HasAttribute("disabled")));
            Assert.Contains("Running now", page.Markup);
        }

        [Fact]
        public void WhileARunIsInProgress_ItCanBeStopped()
        {
            var page = Render<Home>();
            Button(page, "Collect data").Click();
            WaitForStart();

            page.WaitForAssertion(() => Button(page, "Stop"));
            Assert.True(Button(page, "Collect data").HasAttribute("disabled"));
            Button(page, "Stop").Click();

            page.WaitForAssertion(() => Assert.Contains("Stopped", page.Find(".run-head").TextContent));
        }

        [Fact]
        public void WithoutASignIn_SaysHowToSignIn()
        {
            var page = Render<Home>();

            Assert.Contains("No refresh token found. Sign in to Schwab to create one.", page.Markup);
        }

        [Fact]
        public void SignInProblems_AreShownOnTheCard()
        {
            var page = Render<Home>();

            Button(page, "Sign in to Schwab").Click();

            page.WaitForAssertion(() => Assert.Contains("Missing Schwab settings: schwab_appkey", page.Find(".card").TextContent));
        }

        [Fact]
        public void TheMinutePriceSwitch_StartsAsSet_AndIsSavedForTheScheduledRunner()
        {
            // What the runner does when it starts: its own settings, with the saved file over them.
            bool Runner() => MinuteBarSettings.From(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["MinuteBars:DailyDownload"] = "true" }).AddLiveSettings(_config).Build()).DailyDownload;
            var page = Render<Home>();
            Assert.True(page.Find("input[role=switch]").IsChecked());
            Assert.False(File.Exists(SettingsFile));

            page.Find("input[role=switch]").Change(false);

            Assert.False(page.Find("input[role=switch]").IsChecked());
            Assert.False(Runner());
            Assert.False(Render<Home>().Find("input[role=switch]").IsChecked());

            page.Find("input[role=switch]").Change(true);

            Assert.True(page.Find("input[role=switch]").IsChecked());
            Assert.True(Runner());
            Assert.Empty(_runner.Started);
        }

        [Fact]
        public void WhenTheMinutePriceSwitchCantBeSaved_ItSaysSo_AndStaysAsItWas()
        {
            var page = Render<Home>();
            File.WriteAllText(SettingsFile, "not settings");

            page.Find("input[role=switch]").Change(false);

            Assert.StartsWith("Couldn't save the change", page.Find("[role=alert]").TextContent);
            Assert.True(page.Find("input[role=switch]").IsChecked());
            Assert.Equal("not settings", File.ReadAllText(SettingsFile));
        }

        private List<string> WaitForStart()
        {
            var deadline = DateTime.UtcNow.Add(TestTimeouts.Render);
            while (_runner.Started.Count == 0 && DateTime.UtcNow < deadline) { Thread.Sleep(10); }
            return _runner.Started;
        }
    }
}
