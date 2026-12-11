namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIUsage
{
    /// <summary>
    /// The date range the usage pages share, on top of the paging, search and sort columns of PagedQueryDTO. The first day is inclusive and the last day is inclusive too.
    /// </summary>
    public class AIUsageRangeDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the first day of the range (inclusive); null for no start.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day of the range (inclusive); null for no end.
        /// </summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query DTO of the usage list. Bound from the query string of AIUsageController.GetAIUsageList. Sort columns: CreatedAt (default, newest first) and WeightedTokens.
    /// The search text is not used by the list.
    /// </summary>
    public class AIUsageQueryDTO: AIUsageRangeDTO
    {
        /// <summary>
        /// Gets or sets the AI Customer account filter; null for every account.
        /// </summary>
        public int? AccountId { get; set; }

        /// <summary>
        /// Gets or sets the model filter (AIAssistant.Model.Id); null for every model.
        /// </summary>
        public int? ModelId { get; set; }

        /// <summary>
        /// Gets or sets the outcome filter: 1 OK, 2 Error, 3 Blocked; null for all.
        /// </summary>
        public int? Status { get; set; }
    }

    /// <summary>
    /// Query DTO of the usage summary per account. Bound from the query string of AIUsageController.GetAIUsageSummary. The search text is a prefix of the account name. Sort
    /// columns: WeightedTokens (default, highest first), AccountName, and Requests.
    /// </summary>
    public class AIUsageSummaryQueryDTO: AIUsageRangeDTO
    {
    }

    /// <summary>
    /// The usage outcome values (the Outcome column of AIAssistant.AssistantRequest).
    /// </summary>
    public static class AIUsageOutcome
    {
        /// <summary>The call succeeded.</summary>
        public const int Ok = 1;

        /// <summary>The call failed.</summary>
        public const int Error = 2;

        /// <summary>The call was blocked before it was made.</summary>
        public const int Blocked = 3;
    }

    /// <summary>
    /// The limits of the usage queries.
    /// </summary>
    public static class AIUsageLimits
    {
        /// <summary>The longest date range a usage query accepts, in days, so a query never scans the history of many years at once.</summary>
        public const int MaxRangeDays = 400;

        /// <summary>The sort columns of the usage list (the whitelist of AIAssistant.usp_Usage_Manage ActionId 5).</summary>
        public static readonly IReadOnlyCollection<string> ListSortColumns = ["CreatedAt", "WeightedTokens"];

        /// <summary>The sort columns of the usage summary (the whitelist of AIAssistant.usp_Usage_Manage ActionId 6).</summary>
        public static readonly IReadOnlyCollection<string> SummarySortColumns = ["AccountName", "Requests", "WeightedTokens"];
    }
}
