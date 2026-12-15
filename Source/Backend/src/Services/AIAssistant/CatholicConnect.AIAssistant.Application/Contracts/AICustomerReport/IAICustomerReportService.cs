namespace CatholicConnect.AIAssistant.Application.Contracts.AICustomerReport
{
    /// <summary>
    /// Service contract of the AI Customer Report of the Acutis portal. Acts as the business-logic layer between AICustomerReportController and IAICustomerReportRepository. A row never holds chat text.
    /// </summary>
    public interface IAICustomerReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the customers with their usage in a date range, with the totals of every matching customer.
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>ResultArgs containing the AICustomerReportPageResult.</returns>
        Task<ResultArgs> GetAICustomerReportAsync(AICustomerReportQueryDTO query);

        #endregion GET Methods
    }
}
