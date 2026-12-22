using Microsoft.Extensions.Configuration;
using System;
using System.Linq;

namespace NumbersGoUp.Local
{
    /// <summary>
    /// Settings for the local runner, bound from the "LocalRunner" configuration section.
    /// Defaults mirror the NumbersGoUpFunctions "Trade" timer trigger (0 15 9 * * 1-5).
    /// </summary>
    public class LocalRunnerOptions
    {
        public const string SECTION = "LocalRunner";

        /// <summary>Time of day the job runs, in <see cref="TimeZone"/>.</summary>
        public TimeSpan RunTime { get; set; } = new TimeSpan(9, 15, 0);

        /// <summary>Windows or IANA time zone id used for <see cref="RunTime"/> and <see cref="RunDays"/>.</summary>
        public string TimeZone { get; set; } = "Eastern Standard Time";

        private static readonly DayOfWeek[] Weekdays = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        /// <summary>Days the job runs. Defaults to Monday-Friday when not configured.</summary>
        public DayOfWeek[] RunDays { get; set; }

        /// <summary>
        /// If the machine was asleep or the app was started late, still run when it is at most this many minutes past <see cref="RunTime"/>.
        /// </summary>
        public int CatchUpMinutes { get; set; } = 60;

        /// <summary>The job is cancelled after this many minutes (the Azure function used 9 minutes).</summary>
        public int MaxRunMinutes { get; set; } = 120;

        /// <summary>Years of bar history to collect and keep.</summary>
        public int LookbackYears { get; set; } = 6;

        /// <summary>
        /// Trading is opt-in. When false the trade step is skipped (data collection still runs),
        /// which prevents double-trading while the Azure function is still enabled.
        /// </summary>
        public bool EnableTrading { get; set; } = false;

        public static LocalRunnerOptions FromConfiguration(IConfiguration configuration)
        {
            var options = new LocalRunnerOptions();
            configuration.GetSection(SECTION).Bind(options);
            return options;
        }

        public TimeZoneInfo GetTimeZone() => TimeZoneInfo.FindSystemTimeZoneById(TimeZone);

        public bool IsRunDay(DayOfWeek day) => (RunDays?.Length > 0 ? RunDays : Weekdays).Contains(day);

        /// <summary>
        /// Whether the job should run at <paramref name="now"/> (already in <see cref="TimeZone"/>): a run day, at or up to
        /// <see cref="CatchUpMinutes"/> after <see cref="RunTime"/>, and not already run that day.
        /// </summary>
        public bool IsDue(DateTime now, DateTime? lastRunDate)
        {
            if (lastRunDate == now.Date || !IsRunDay(now.DayOfWeek)) { return false; }
            var sinceRunTime = now.TimeOfDay - RunTime;
            return sinceRunTime >= TimeSpan.Zero && sinceRunTime <= TimeSpan.FromMinutes(CatchUpMinutes);
        }
    }
}
