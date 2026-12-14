namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIUsage
{
    /// <summary>
    /// One row of the usage list: one model call with its token counts and weighted tokens. Mapped by Dapper from AIAssistant.usp_Usage_Manage (ActionId 5). There is never chat text in a usage row.
    /// </summary>
    public class AIUsageResult
    {
        /// <summary>
        /// Gets or sets the request identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the AI Customer account.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the name of the customer: the parish name, or the diocese name for a diocese account.
        /// </summary>
        public string? AccountName { get; set; }

        /// <summary>
        /// Gets or sets the kind of customer: 1 diocese, 2 parish.
        /// </summary>
        public int? TenantType { get; set; }

        /// <summary>
        /// Gets or sets the portal user who asked.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the name of that user.
        /// </summary>
        public string? UserName { get; set; }

        /// <summary>
        /// Gets or sets the key source: 1 platform key, 2 client key.
        /// </summary>
        public int? KeySource { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether OptionC pays for the call (a platform key).
        /// </summary>
        public bool IsBillable { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string? ProviderName { get; set; }

        /// <summary>
        /// Gets or sets the model code.
        /// </summary>
        public string? ModelCode { get; set; }

        /// <summary>
        /// Gets or sets the input tokens.
        /// </summary>
        public long InputTokens { get; set; }

        /// <summary>
        /// Gets or sets the output tokens.
        /// </summary>
        public long OutputTokens { get; set; }

        /// <summary>
        /// Gets or sets the cache read tokens.
        /// </summary>
        public long CacheReadTokens { get; set; }

        /// <summary>
        /// Gets or sets the cache write tokens.
        /// </summary>
        public long CacheWriteTokens { get; set; }

        /// <summary>
        /// Gets or sets the weighted tokens the call counted against the key limit.
        /// </summary>
        public long WeightedTokens { get; set; }

        /// <summary>
        /// Gets or sets the outcome: 1 OK, 2 Error, 3 Blocked.
        /// </summary>
        public int Outcome { get; set; }

        /// <summary>
        /// Gets or sets the error code of a failed call.
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the token counts are an estimate.
        /// </summary>
        public bool IsEstimated { get; set; }

        /// <summary>
        /// Gets or sets when the call was made (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets where the answer came from: 1 a model call, 2 answered from the FAQ (no key, provider or model, no tokens).
        /// </summary>
        public int Source { get; set; }

        /// <summary>
        /// Gets or sets the model tokens an answer from the FAQ is estimated to have saved; 0 for a model call.
        /// </summary>
        public long SavedTokens { get; set; }
    }

    /// <summary>
    /// One account of the usage summary: its requests and tokens in the date range. Mapped by Dapper from AIAssistant.usp_Usage_Manage (ActionId 6).
    /// </summary>
    public class AIUsageSummaryResult: AIUsageTotalsResult
    {
        /// <summary>
        /// Gets or sets the AI Customer account.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the name of the customer.
        /// </summary>
        public string? AccountName { get; set; }

        /// <summary>
        /// Gets or sets the kind of customer: 1 diocese, 2 parish.
        /// </summary>
        public int? TenantType { get; set; }
    }

    /// <summary>
    /// The totals of a set of usage rows: the columns an account row and the totals row of the summary share.
    /// </summary>
    public class AIUsageTotalsResult
    {
        /// <summary>
        /// Gets or sets the number of requests.
        /// </summary>
        public long Requests { get; set; }

        /// <summary>
        /// Gets or sets the weighted tokens.
        /// </summary>
        public long WeightedTokens { get; set; }

        /// <summary>
        /// Gets or sets the input tokens.
        /// </summary>
        public long InputTokens { get; set; }

        /// <summary>
        /// Gets or sets the output tokens.
        /// </summary>
        public long OutputTokens { get; set; }

        /// <summary>
        /// Gets or sets the number of requests answered from the FAQ (no model call, no tokens); they are also counted in <see cref="Requests"/>.
        /// </summary>
        public long FaqAnswerCount { get; set; }

        /// <summary>
        /// Gets or sets the sum of the model tokens the FAQ answers are estimated to have saved.
        /// </summary>
        public long SavedTokens { get; set; }

        /// <summary>
        /// Gets or sets the tokens read from the provider cache.
        /// </summary>
        public long CacheReadTokens { get; set; }

        /// <summary>
        /// Gets or sets the tokens written to the provider cache.
        /// </summary>
        public long CacheWriteTokens { get; set; }

        /// <summary>
        /// Gets or sets the share of the input that came from the provider cache, between 0 and 1: cache read tokens divided by the input, cache read and cache write tokens; null when no input was sent.
        /// </summary>
        public decimal? CacheHitRatio { get; set; }
    }

    /// <summary>
    /// One page of the usage summary: the accounts of the page and the totals of all matching accounts.
    /// </summary>
    public class AIUsageSummaryPageResult: PagedResult<AIUsageSummaryResult>
    {
        /// <summary>
        /// Gets or sets the totals of every matching account, not only of the page.
        /// </summary>
        public AIUsageTotalsResult Totals { get; set; } = new();
    }
}
