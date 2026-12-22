namespace NumbersGoUp.Local
{
    /// <summary>
    /// Run types, copied from the RUN_TYPE values of the NumbersGoUp trading app (NumbersGoUp/Program.cs).
    /// </summary>
    public static class RunTypes
    {
        public const string DATA_COLLECT_RUN = "collect";
        public const string TRADE_RUN = "trade";
        public const string RUN_BOTH = "both";
        public const string BOOTSTRAP_RUN = "bootstrap";
    }
}

namespace NumbersGoUp.Local
{
    /// <summary>How a <see cref="LocalJob"/> run ended. NGUInterface addition.</summary>
    public enum RunOutcome { Succeeded, Failed, Cancelled, TimedOut }
}
