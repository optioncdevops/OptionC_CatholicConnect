namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The settings of the daily job that charges the due automatic instalments (section RecurringCharge, contract 3: Donor owns the schedule).
    /// Off by default and in Development; registered only when MattMoney:Enabled is true (never with the stub).
    /// </summary>
    public class RecurringChargeSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "RecurringCharge";

        /// <summary>Gets or sets a value indicating whether the job runs.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the job also runs once right after the start (a catch-up after a restart, and the e2e check).</summary>
        public bool RunOnStart { get; set; }

        /// <summary>Gets or sets the time of day (server clock) the job runs, 02:00 by default.</summary>
        public TimeSpan RunAt { get; set; } = new(2, 0, 0);

        /// <summary>Gets or sets the most instalments one claim takes (100 by default); a run claims again until none is due.</summary>
        public int BatchSize { get; set; } = 100;

        /// <summary>Gets or sets the most claims of one run (20 by default), a bound on one night's work.</summary>
        public int MaxBatchesPerRun { get; set; } = 20;

        /// <summary>Gets or sets the pause between two charges, in milliseconds (500 by default), so MattMoney is not flooded.</summary>
        public int PauseMilliseconds { get; set; } = 500;

        /// <summary>Gets or sets how many days late an instalment is still charged (3 by default); older ones (the legacy rows) are never charged.</summary>
        public int MaxDaysOverdue { get; set; } = 3;
    }
}
