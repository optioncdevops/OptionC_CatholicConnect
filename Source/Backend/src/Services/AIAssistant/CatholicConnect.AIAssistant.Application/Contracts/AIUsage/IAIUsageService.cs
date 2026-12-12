namespace CatholicConnect.AIAssistant.Application.Contracts.AIUsage
{
    /// <summary>
    /// Service contract of the usage reports of the AI Usage page of the Acutis portal. Acts as the business-logic layer between AIUsageController and IAIUsageRepository.
    /// A usage row never holds chat text.
    /// </summary>
    public interface IAIUsageService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the usage rows.
        /// </summary>
        /// <param name="query">The filters, the date range and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIUsageResult.</returns>
        Task<ResultArgs> GetAIUsageListAsync(AIUsageQueryDTO query);

        /// <summary>
        /// Returns one page of the usage per account for a date range, with the totals.
        /// </summary>
        /// <param name="query">The date range and the paging columns.</param>
        /// <returns>ResultArgs containing the AIUsageSummaryPageResult.</returns>
        Task<ResultArgs> GetAIUsageSummaryAsync(AIUsageSummaryQueryDTO query);

        #endregion GET Methods
    }
}
