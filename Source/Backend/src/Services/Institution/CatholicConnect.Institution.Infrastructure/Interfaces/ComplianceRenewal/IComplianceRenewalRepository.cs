namespace CatholicConnect.Institution.Infrastructure.Interfaces.ComplianceRenewal
{
    /// <summary>
    /// Data access of the Compliance Renewals page and dashboard card (Institutions phase IN5): Institution.usp_ComplianceRenewal_Manage (script 845). The institution comes
    /// from UserContextData.
    /// </summary>
    public interface IComplianceRenewalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the items to renew (ActionId 1).
        /// </summary>
        /// <param name="query">The window, the kind, paging, search and sort.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<ComplianceRenewalResult>> GetListAsync(ComplianceRenewalQueryDTO query);

        /// <summary>
        /// Reads the counts of the dashboard card (ActionId 2).
        /// </summary>
        /// <returns>The counts.</returns>
        Task<ComplianceSummaryResult> GetSummaryAsync();

        #endregion GET Methods
    }

    /// <summary>
    /// Data access of the daily reminder job (Institutions phase IN5): Institution.usp_ComplianceReminder_Manage (script 846). Runs without a token, across institutions.
    /// </summary>
    public interface IComplianceReminderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every item to remind now (ActionId 1).
        /// </summary>
        /// <returns>The items, by institution and due date.</returns>
        Task<List<ComplianceReminderItemResult>> GetDueItemsAsync();

        /// <summary>
        /// Reads the recipients of institutions (ActionId 2).
        /// </summary>
        /// <param name="institutionIds">The institutions.</param>
        /// <returns>The recipients with what each may see.</returns>
        Task<List<ComplianceReminderRecipientResult>> GetRecipientsAsync(IReadOnlyCollection<int> institutionIds);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the reminders sent (ActionId 3).
        /// </summary>
        /// <param name="sent">The items and thresholds mailed.</param>
        /// <returns>The rows added.</returns>
        Task<int> RecordSentAsync(IReadOnlyCollection<ComplianceReminderSentDTO> sent);

        #endregion POST Methods
    }
}
