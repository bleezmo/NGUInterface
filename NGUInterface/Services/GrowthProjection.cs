namespace NGUInterface.Services
{
    /// <summary>Yearly return, volatility and worst drop (0.189 = 18.9%) measured while holding a share of the account as cash.</summary>
    public sealed record CashOutcome(double Cash, double Return, double Volatility, double WorstDrop);

    /// <summary>A point in the projection, in multiples of the starting amount.</summary>
    public sealed record ProjectedYear(double Year, double Low, double Middle, double High);

    /// <summary>Past results a projection is based on, at several cash shares. Results in between are interpolated.</summary>
    public sealed class ProjectionBasis
    {
        /// <summary>Half the width of the band in standard deviations: 9 in 10 outcomes fall inside it.</summary>
        public const double BandDeviations = 1.645;
        public const int Years = 10;

        private readonly CashOutcome[] _outcomes;
        private ProjectionBasis(string name, string note, params CashOutcome[] outcomes) { Name = name; Note = note; _outcomes = outcomes; }

        public string Name { get; }
        public string Note { get; }

        /// <summary>Live's settings in the simulator, June 2015 to August 2025, no withdrawals or interest: "the smoothest growth a cash reserve can give" in Simulations/README.md.</summary>
        public static readonly ProjectionBasis Simulation = new("App's simulation",
            "From the simulation of live's settings, 2015 to 2025: after 30% tax on gains as they were taken, with no interest on the cash. Those were strong years for stocks, so the next 10 could easily grow less.",
            new(0, .189, .227, .353), new(.20, .148, .180, .274), new(.30, .131, .159, .246), new(.40, .110, .137, .214),
            new(.50, .091, .116, .188), new(.60, .073, .092, .152), new(.70, .059, .070, .116));

        /// <summary>The S&amp;P 500 with dividends at the same cash shares, 1990 to 2026: Treasury bill interest on the cash, 30% tax on gains and interest.</summary>
        public static readonly ProjectionBasis Index = new("S&P 500 since 1990",
            "From the S&P 500 with dividends, 1990 to 2026, which includes the 2000–02 and 2008 crashes: after 30% tax on gains as they were taken, with Treasury bill interest on the cash. It is a more cautious view: it assumes the app does no better than the index.",
            new(0, .106, .180, .553), new(.10, .097, .165, .520), new(.20, .084, .146, .474), new(.30, .071, .128, .428), new(.40, .060, .109, .379),
            new(.50, .049, .091, .326), new(.60, .039, .074, .256), new(.70, .029, .055, .202));

        public static readonly IReadOnlyList<ProjectionBasis> All = new[] { Simulation, Index };

        /// <summary>The largest cash share that was measured.</summary>
        public double MaxCash => _outcomes[^1].Cash;

        public CashOutcome At(double cash)
        {
            cash = Math.Clamp(cash, 0, MaxCash);
            var i = Math.Max(1, Array.FindIndex(_outcomes, o => o.Cash >= cash));
            var (a, b) = (_outcomes[i - 1], _outcomes[i]);
            var t = (cash - a.Cash) / (b.Cash - a.Cash);
            double Mix(double x, double y) => x + (y - x) * t;
            return new(cash, Mix(a.Return, b.Return), Mix(a.Volatility, b.Volatility), Mix(a.WorstDrop, b.WorstDrop));
        }

        /// <summary>
        /// Growth from 1 at year 0: the middle line compounds at the return, and the band around it widens with the square root of time,
        /// as it does when each year's return is independent of the last (a lognormal random walk).
        /// </summary>
        public IReadOnlyList<ProjectedYear> Project(double cash, int pointsPerYear = 1)
        {
            var outcome = At(cash);
            var growth = Math.Log(1 + outcome.Return);
            return Enumerable.Range(0, Years * pointsPerYear + 1).Select(i =>
            {
                var year = (double)i / pointsPerYear;
                var spread = BandDeviations * outcome.Volatility * Math.Sqrt(year);
                return new ProjectedYear(year, Math.Exp(growth * year - spread), Math.Exp(growth * year), Math.Exp(growth * year + spread));
            }).ToArray();
        }
    }
}
