namespace CatholicConnect.Institution.Infrastructure.Models.Output.ComplianceRenewal
{
    /// <summary>
    /// The person and the due date of a Compliance Renewals item, shared by the list (747 ActionId 1) and the reminder job (748 ActionId 1).
    /// </summary>
    public class ComplianceItemBaseResult
    {
        /// <summary>Gets or sets the kind (1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist).</summary>
        public byte ItemKind { get; set; }

        /// <summary>Gets or sets the record identifier (a safe-environment record or a credential).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the person's first name, or null.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the person's last name, or null.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the item name ("Safe Environment" or the credential type).</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the due date.</summary>
        public DateTime DueOn { get; set; }

        /// <summary>Gets or sets the days from today to the due date (negative when overdue).</summary>
        public int DaysLeft { get; set; }
    }

    /// <summary>
    /// A row of the Compliance Renewals list (Institution.usp_ComplianceRenewal_Manage ActionId 1).
    /// </summary>
    public class ComplianceRenewalResult: ComplianceItemBaseResult
    {
        /// <summary>Gets or sets the newest current staff row of the person (the Staff Details link).</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the status: 1 Later, 2 Due Soon, 3 Overdue.</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// The counts of the Compliance Renewals dashboard card (Institution.usp_ComplianceRenewal_Manage ActionId 2).
    /// </summary>
    public class ComplianceSummaryResult
    {
        /// <summary>Gets or sets the items overdue.</summary>
        public int Overdue { get; set; }

        /// <summary>Gets or sets the items due from today to today + 30 days.</summary>
        public int DueIn30 { get; set; }

        /// <summary>Gets or sets the items due from today to today + 60 days.</summary>
        public int DueIn60 { get; set; }

        /// <summary>Gets or sets the items due from today to today + 90 days.</summary>
        public int DueIn90 { get; set; }

        /// <summary>Gets or sets the current persons whose safe environment has expired.</summary>
        public int SafeEnvironmentExpired { get; set; }

        /// <summary>Gets or sets the current persons who are not cleared (no record, check not cleared or no training).</summary>
        public int SafeEnvironmentNotCleared { get; set; }

        /// <summary>Gets or sets the current persons.</summary>
        public int CurrentStaff { get; set; }
    }

    /// <summary>
    /// An item the reminder job mails now (Institution.usp_ComplianceReminder_Manage ActionId 1).
    /// </summary>
    public class ComplianceReminderItemResult: ComplianceItemBaseResult
    {
        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the institution's name.</summary>
        public string InstitutionName { get; set; } = string.Empty;

        /// <summary>Gets or sets the record kind (1 safe environment, 2 credential).</summary>
        public byte LogKind { get; set; }

        /// <summary>Gets or sets the threshold reached (90, 60, 30, 0 days).</summary>
        public short Threshold { get; set; }
    }

    /// <summary>
    /// A recipient of the reminders of an institution (Institution.usp_ComplianceReminder_Manage ActionId 2).
    /// </summary>
    public class ComplianceReminderRecipientResult
    {
        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the account.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name, or null.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets a value indicating whether the account sees safe-environment items (Admin, feature 6 or 11).</summary>
        public bool SeesSafeEnvironment { get; set; }

        /// <summary>Gets or sets a value indicating whether the account sees credentials (Admin, feature 6 or 12).</summary>
        public bool SeesCredentials { get; set; }
    }
}
