namespace CatholicConnect.Institution.Infrastructure.Models.Input.ComplianceRenewal
{
    /// <summary>
    /// The query of the Compliance Renewals list: the shared paging, search (prefix of the last or first name) and sort (name, item, kind, dueOn), the window and the kind.
    /// Bound from the query string of ComplianceRenewalController.GetComplianceRenewals.
    /// </summary>
    public class ComplianceRenewalQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the window: 1 overdue, 30 / 60 / 90 due within that many days, or null for overdue and the next 90 days.</summary>
        public int? Window { get; set; }

        /// <summary>Gets or sets the kind (ComplianceItemKind: 1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist), or null for every kind.</summary>
        public byte? ItemKind { get; set; }
    }

    /// <summary>
    /// The reminders the job has mailed, recorded so that a threshold is never mailed twice (Institution.usp_ComplianceReminder_Manage ActionId 3). Never bound from a request.
    /// </summary>
    public class ComplianceReminderSentDTO
    {
        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the record kind (1 safe environment, 2 credential).</summary>
        public byte LogKind { get; set; }

        /// <summary>Gets or sets the record identifier.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the due date the reminder was sent for.</summary>
        public DateTime DueOn { get; set; }

        /// <summary>Gets or sets the threshold (90, 60, 30, 0 days).</summary>
        public short Threshold { get; set; }
    }
}
