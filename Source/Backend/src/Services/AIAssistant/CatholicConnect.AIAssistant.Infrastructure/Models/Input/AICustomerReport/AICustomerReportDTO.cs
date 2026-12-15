namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomerReport
{
    /// <summary>
    /// Query DTO of the AI Customer Report. Bound from the query string of AICustomerReportController.GetAICustomerReport. The date range (both days required, the last day included) and the paging columns
    /// come from AIUsageRangeDTO. The search text is a prefix of the customer name. Sort columns: CustomerName, IsEnabled, Requests, WeightedTokens (the default, highest first) and LastUsedAt.
    /// </summary>
    public class AICustomerReportQueryDTO: AIUsageRangeDTO
    {
        /// <summary>
        /// Gets or sets the kind of customer filter: 1 diocese, 2 parish; null for both.
        /// </summary>
        public int? TenantType { get; set; }

        /// <summary>
        /// Gets or sets the filter on the assistant switch of the customer; null for all.
        /// </summary>
        public bool? IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets the usage filter: 1 the customers with usage in the range, 2 the customers with no usage in the range; null for all.
        /// </summary>
        public int? Usage { get; set; }
    }

    /// <summary>
    /// The usage filter values of the AI Customer Report.
    /// </summary>
    public static class AICustomerReportUsage
    {
        /// <summary>Only the customers that made at least one request in the range.</summary>
        public const int WithUsage = 1;

        /// <summary>Only the customers that made no request in the range.</summary>
        public const int NoUsage = 2;
    }

    /// <summary>
    /// The limits of the AI Customer Report query.
    /// </summary>
    public static class AICustomerReportLimits
    {
        /// <summary>The sort columns of the report (the whitelist of AIAssistant.usp_CustomerReport_Manage ActionId 1).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["CustomerName", "IsEnabled", "Requests", "WeightedTokens", "LastUsedAt"];
    }
}
