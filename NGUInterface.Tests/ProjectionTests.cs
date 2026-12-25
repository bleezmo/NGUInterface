using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NGUInterface.Components.Layout;
using NGUInterface.Components.Pages;
using NGUInterface.Services;
using NumbersGoUpBase.Services;
using NumbersGoUpBase.Utils;

namespace NGUInterface.Tests
{
    public class GrowthProjectionTests
    {
        public static TheoryData<ProjectionBasis> Bases => new(ProjectionBasis.All);

        [Fact]
        public void MeasuredShares_AreUsedAsTheyAre_AndTheRestInterpolated()
        {
            Assert.Equal(new CashOutcome(.40, .110, .137, .214), ProjectionBasis.Simulation.At(.40));
            Assert.Equal(.189, ProjectionBasis.Simulation.At(0).Return, 6);
            Assert.Equal((.189 + .148) / 2, ProjectionBasis.Simulation.At(.10).Return, 6);
            Assert.Equal(.059, ProjectionBasis.Simulation.At(.95).Return, 6);
        }

        [Theory, MemberData(nameof(Bases))]
        public void MoreCash_AlwaysMeansLessGrowth_AndANarrowerBand(ProjectionBasis basis)
        {
            for (var percent = 1; percent <= basis.MaxCash * 100; percent++)
            {
                var (less, more) = (basis.Project((percent - 1) / 100.0), basis.Project(percent / 100.0));
                for (var year = 1; year <= ProjectionBasis.Years; year++)
                {
                    Assert.True(more[year].Middle < less[year].Middle);
                    Assert.True(more[year].High - more[year].Low < less[year].High - less[year].Low);
                }
                Assert.True(basis.At(percent / 100.0).WorstDrop < basis.At((percent - 1) / 100.0).WorstDrop);
            }
        }

        [Theory, MemberData(nameof(Bases))]
        public void TheLines_StartTogether_CompoundYearly_AndTheBandWidens(ProjectionBasis basis)
        {
            var years = basis.Project(.20);

            Assert.Equal(ProjectionBasis.Years + 1, years.Count);
            Assert.Equal(new ProjectedYear(0, 1, 1, 1), years[0]);
            Assert.Equal(Math.Pow(1 + basis.At(.20).Return, 10), years[10].Middle, 9);
            Assert.All(years.Skip(1), y => Assert.True(y.Low < y.Middle && y.Middle < y.High));
            // Twice as wide after four years as after one.
            Assert.Equal(2 * Math.Log(years[1].High / years[1].Low), Math.Log(years[4].High / years[4].Low), 9);
            Assert.Equal(years[3], basis.Project(.20, 12)[36]);
        }

        /// <summary>Nine in ten random walks with the same yearly growth and volatility end inside the band.</summary>
        [Fact]
        public void TheBand_HoldsNineInTenOutcomes()
        {
            var outcome = ProjectionBasis.Simulation.At(.20);
            var end = ProjectionBasis.Simulation.Project(.20)[^1];
            var random = new Random(1);
            var inside = 0;
            const int walks = 20_000;
            for (var walk = 0; walk < walks; walk++)
            {
                var log = 0.0;
                for (var year = 0; year < 10; year++)
                {
                    var normal = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
                    log += Math.Log(1 + outcome.Return) + outcome.Volatility * normal;
                }
                if (Math.Exp(log) >= end.Low && Math.Exp(log) <= end.High) { inside++; }
            }
            Assert.InRange((double)inside / walks, .89, .91);
        }
    }

    /// <summary>The Projection page, saving to a temporary folder.</summary>
    public sealed class ProjectionPageTests : BunitContext
    {
        private readonly string _dir = Directory.CreateTempSubdirectory("ngui-projection-").FullName;
        private string FilePath => Path.Combine(_dir, "live_settings.json");
        private IConfigurationRoot? _config;

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            Directory.Delete(_dir, true);
        }

        private IConfigurationRoot Configuration()
        {
            var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [LiveSettings.FILE_KEY] = FilePath, ["FixedCash:Enabled"] = "false", ["FixedCash:Share"] = "0.20" });
            return settings.AddLiveSettings(settings.Build()).Build();
        }

        private IRenderedComponent<Projection> Open(bool shown = true)
        {
            Services.AddSingleton(Options.Create(new NguiOptions { ShowProjection = shown }));
            _config = Configuration();
            Services.AddSingleton(new CashSetting(_config, NullLogger<CashSetting>.Instance));
            return Render<Projection>();
        }

        private static double[] Figures(IRenderedComponent<Projection> page) =>
            page.FindAll(".figures strong").Select(f => double.Parse(f.TextContent.Trim('%', '$'), System.Globalization.NumberStyles.Any)).ToArray();

        private static string LastRow(IRenderedComponent<Projection> page) => string.Join(" ", page.FindAll(".table-view tbody tr").Last().Children.Skip(1).Select(c => c.TextContent));

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ThePageAndItsLink_AreOnlyThere_WhenTurnedOn(bool shown)
        {
            var page = Open(shown);

            Assert.Equal(shown ? 1 : 0, page.FindAll("#cash").Count);
            Assert.Equal(shown ? 1 : 0, page.FindAll(".cash-setting button").Count);
            Assert.Equal(shown, Render<MainLayout>().Markup.Contains("href=\"projection\""));
            Assert.False(new NguiOptions().ShowProjection);
        }

        [Fact]
        public void StartsAtLivesSetting_WhichIsNoneWhileFixedCashIsOff()
        {
            var page = Open();

            Assert.Equal("0", page.Find("#cash").GetAttribute("value"));
            Assert.Contains("Live is set to hold 0%", page.Markup);
            Assert.True(page.Find(".cash-setting button").HasAttribute("disabled"));
            Assert.Equal(new[] { 18.9, 22.7, 35.3 }, Figures(page).Take(3));
            Assert.Equal(3, page.FindAll("svg path.middle, svg path.edge").Count);
            Assert.False(File.Exists(FilePath));
        }

        [Fact]
        public void MovingTheSlider_LowersGrowthAndSwings_OnTheSameScale_WithoutSaving()
        {
            var page = Open();
            var (before, scale) = (Figures(page), page.Find(".y-axis").TextContent);
            page.Find("#cash").Input("40");

            var after = Figures(page);
            Assert.Equal(new[] { 11.0, 13.7, 21.4 }, after.Take(3));
            Assert.All(before.Zip(after), f => Assert.True(f.Second < f.First));
            Assert.Equal(scale, page.Find(".y-axis").TextContent);
            Assert.Contains("up to 10% of the account a day", page.Markup);
            Assert.False(File.Exists(FilePath));
        }

        [Fact]
        public void Save_IsWhatTheNextRunReads_AndWhatThePageOpensWith()
        {
            var page = Open();
            page.Find("#cash").Input("35");
            page.Find(".cash-setting button").Click();

            Assert.Contains("Saved. Live keeps 35%", page.Find("[role=status]").TextContent);
            Assert.True(page.Find(".cash-setting button").HasAttribute("disabled"));
            foreach (var settings in new[] { FixedCashSettings.From(_config!), FixedCashSettings.From(Configuration()) })
            {
                Assert.Equal((true, 0.35), (settings.Enabled, settings.Share));
            }
            Assert.Equal("35", Render<Projection>().Find("#cash").GetAttribute("value"));

            page.Find("#cash").Input("0");
            page.Find(".cash-setting button").Click();
            Assert.False(FixedCashSettings.From(_config!).Enabled);
        }

        [Fact]
        public void AFailedSave_SaysSo_AndKeepsTheOldValue()
        {
            var page = Open();
            Directory.CreateDirectory(FilePath); // a folder in the way
            page.Find("#cash").Input("35");
            page.Find(".cash-setting button").Click();

            Assert.Contains("live is still set to 0%", page.Find("[role=alert]").TextContent);
            Assert.False(page.Find(".cash-setting button").HasAttribute("disabled"));
        }

        [Fact]
        public void TheStartingAmount_AndTheBasis_ChangeTheDollars()
        {
            var page = Open();
            var simulated = LastRow(page);
            page.Find(".amount input").Change("20000");
            Assert.NotEqual(simulated, LastRow(page));
            Assert.Contains("$20,000", page.Find(".table-view tbody tr").TextContent);

            page.FindAll(".segmented button")[1].Click();
            Assert.Equal(new[] { 10.6, 18.0, 55.3 }, Figures(page).Take(3));
            Assert.Contains("S&amp;P 500 with dividends", page.Markup);
        }

        [Fact]
        public void HoveringAYear_ShowsItsThreeValues()
        {
            var page = Open();
            page.FindAll(".hit")[10].TriggerEvent("onpointerenter", new Microsoft.AspNetCore.Components.Web.PointerEventArgs());

            var tooltip = page.Find(".chart-tooltip");
            Assert.Contains($"{DateTime.Today.Year + 10} (10 years)", tooltip.TextContent);
            Assert.Equal(LastRow(page), string.Join(" ", tooltip.QuerySelectorAll("strong").Select(v => v.TextContent).Reverse()));
        }
    }
}
