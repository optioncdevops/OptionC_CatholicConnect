namespace CatholicConnect.Institution.Application.Contracts.ComplianceRenewal
{
    /// <summary>
    /// Business logic of the Compliance Renewals page and dashboard card (Institutions phase IN5, feature 6).
    /// </summary>
    public interface IComplianceRenewalService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the items to renew.
        /// </summary>
        /// <param name="query">The window, the kind, paging, search and sort.</param>
        /// <returns>ResultArgs containing a PagedResult of ComplianceRenewalResult.</returns>
        Task<ResultArgs> GetListAsync(ComplianceRenewalQueryDTO query);

        /// <summary>
        /// Returns the counts of the dashboard card.
        /// </summary>
        /// <returns>ResultArgs containing a ComplianceSummaryResult.</returns>
        Task<ResultArgs> GetSummaryAsync();

        #endregion GET Methods
    }

    /// <summary>
    /// One run of the daily compliance reminder job (Institutions phase IN5, IN5-9): mails the items that reached 90, 60 or 30 days before their renewal date, or are due today.
    /// </summary>
    public interface IComplianceReminderService
    {
        #region POST Methods

        /// <summary>
        /// Sends the reminders due now and records them; never throws.
        /// </summary>
        /// <param name="cancellationToken">Stops the run between two mails.</param>
        /// <returns>ResultArgs with the counts of the run.</returns>
        Task<ResultArgs> SendRemindersAsync(CancellationToken cancellationToken = default);

        #endregion POST Methods
    }
}
