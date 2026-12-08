namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// The settings of the daily job that mails the compliance reminders of the Institution portal (section ComplianceReminder, Institutions phase IN5, decision T9).
    /// Off by default; the mails themselves also need SMTPMailConfig:SendMailFlag "1".
    /// </summary>
    public class ComplianceReminderSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "ComplianceReminder";

        /// <summary>Gets or sets a value indicating whether the job runs.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the job also runs once right after the start (a catch-up after a restart).</summary>
        public bool RunOnStart { get; set; }

        /// <summary>Gets or sets the time of day (server clock) the job runs, 06:00 by default.</summary>
        public TimeSpan RunAt { get; set; } = new(6, 0, 0);
    }
}
