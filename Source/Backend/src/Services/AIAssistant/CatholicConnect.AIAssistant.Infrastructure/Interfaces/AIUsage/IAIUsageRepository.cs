namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIUsage
{
    /// <summary>
    /// Data access of the usage reports of the AI Usage page: AIAssistant.usp_Usage_Manage through Dapper. A usage row never holds chat text.
    /// </summary>
    public interface IAIUsageRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the usage rows and the total count (ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">The filters, the date range and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIUsageResult>> GetAIUsageListAsync(AIUsageQueryDTO query);

        /// <summary>
        /// Returns one page of the usage per account for a date range, with the totals of every matching account (ActionId 6, one round trip).
        /// </summary>
        /// <param name="query">The date range and the paging columns.</param>
        /// <returns>The page with the total count and the totals.</returns>
        Task<AIUsageSummaryPageResult> GetAIUsageSummaryAsync(AIUsageSummaryQueryDTO query);

        #endregion GET Methods
    }
}
