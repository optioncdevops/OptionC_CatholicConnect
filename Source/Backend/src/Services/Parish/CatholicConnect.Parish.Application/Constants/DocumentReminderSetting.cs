namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The settings of the document due-date reminder (section DocumentReminder, Documents Center phase DC2): every IntervalMinutes the Parish API notifies the
    /// parishioners of each live, published document that asks for it (RemindDue) when its due date (the tag's Show Until date) is at most DaysBefore days away,
    /// once per due date. With Enabled false the worker does nothing.
    /// </summary>
    public class DocumentReminderSetting
    {
        /// <summary>The name of the configuration section.</summary>
        public const string SectionName = "DocumentReminder";

        /// <summary>Gets or sets a value indicating whether the worker sends reminders.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the minutes between two rounds of the worker (at least 1).</summary>
        public int IntervalMinutes { get; set; } = 60;

        /// <summary>Gets or sets how many days before the due date the reminder is sent (0 is the due date itself).</summary>
        public int DaysBefore { get; set; } = 3;

        /// <summary>Gets or sets the most documents one round reminds.</summary>
        public int BatchSize { get; set; } = 100;
    }
}
