namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AICustomerReport
{
    /// <summary>
    /// Data access of the AI Customer Report of the Acutis portal: AIAssistant.usp_CustomerReport_Manage through Dapper. A row never holds chat text.
    /// </summary>
    public interface IAICustomerReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the customers with their usage in a date range, the total count and the totals of every matching customer (ActionId 1, one round trip).
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page with the total count and the totals.</returns>
        Task<AICustomerReportPageResult> GetAICustomerReportAsync(AICustomerReportQueryDTO query);

        #endregion GET Methods
    }
}
