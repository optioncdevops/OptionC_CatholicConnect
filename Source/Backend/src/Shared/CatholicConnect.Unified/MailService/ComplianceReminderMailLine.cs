namespace CatholicConnect.Unified.MailService
{
    /// <summary>
    /// One line of the compliance reminder mail of the Institution portal (MailContents.InstitutionComplianceReminder, Institutions phase IN5): the person, the item to renew,
    /// the due date already formatted for display and the days left.
    /// </summary>
    public class ComplianceReminderMailLine
    {
        /// <summary>Gets or sets the person's name.</summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item to renew ("Safe Environment" or a licence or certification type).</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the due date, formatted for display.</summary>
        public string DueOn { get; set; } = string.Empty;

        /// <summary>Gets or sets the days from today to the due date (0 = today).</summary>
        public int DaysLeft { get; set; }
    }
}
