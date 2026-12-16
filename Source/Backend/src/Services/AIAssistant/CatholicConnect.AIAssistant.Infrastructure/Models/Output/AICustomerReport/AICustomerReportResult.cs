namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AICustomerReport
{
    /// <summary>
    /// The totals of a set of customers: the columns the totals row of the AI Customer Report holds. Mapped by Dapper from AIAssistant.usp_CustomerReport_Manage (ActionId 1, third result set). The totals
    /// cover every customer that matches the filters, not only the page.
    /// </summary>
    public class AICustomerReportTotalsResult
    {
        /// <summary>Gets or sets the number of customers that match the filters.</summary>
        public int CustomerCount { get; set; }

        /// <summary>Gets or sets the number of those customers with the assistant switched on.</summary>
        public int EnabledCount { get; set; }

        /// <summary>Gets or sets the number of those customers with the assistant switched off.</summary>
        public int DisabledCount { get; set; }

        /// <summary>Gets or sets the number of those customers that made at least one request in the range.</summary>
        public int WithUsageCount { get; set; }

        /// <summary>Gets or sets the number of requests (a model call or an answer from the FAQ).</summary>
        public long Requests { get; set; }

        /// <summary>Gets or sets the weighted tokens.</summary>
        public long WeightedTokens { get; set; }

        /// <summary>Gets or sets the input tokens.</summary>
        public long InputTokens { get; set; }

        /// <summary>Gets or sets the output tokens.</summary>
        public long OutputTokens { get; set; }

        /// <summary>Gets or sets the number of requests answered from the FAQ (also counted in Requests).</summary>
        public long FaqAnswerCount { get; set; }

        /// <summary>Gets or sets the sum of the model tokens the FAQ answers are estimated to have saved.</summary>
        public long SavedTokens { get; set; }
    }

    /// <summary>
    /// One customer of the AI Customer Report: its switch, its users, its usage in the range and its token limit. Mapped by Dapper from AIAssistant.usp_CustomerReport_Manage (ActionId 1, first result set).
    /// A row never holds chat text.
    /// </summary>
    public class AICustomerReportResult
    {
        /// <summary>Gets or sets the AI Customer account.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the kind of customer: 1 diocese, 2 parish.</summary>
        public int TenantType { get; set; }

        /// <summary>Gets or sets the name of the customer: the parish name, or the diocese name for a diocese account.</summary>
        public string? CustomerName { get; set; }

        /// <summary>Gets or sets the name of the diocese (the parish's diocese, or the diocese itself).</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets a value indicating whether the assistant is switched on for the customer.</summary>
        public bool IsEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether every user of the customer may use the assistant.</summary>
        public bool AllowAllUsers { get; set; }

        /// <summary>Gets or sets the number of users allowed one by one.</summary>
        public int AllowedUserCount { get; set; }

        /// <summary>Gets or sets the number of distinct users that made a request in the range.</summary>
        public int ActiveUserCount { get; set; }

        /// <summary>Gets or sets the number of requests in the range (a model call or an answer from the FAQ).</summary>
        public long Requests { get; set; }

        /// <summary>Gets or sets the weighted tokens in the range.</summary>
        public long WeightedTokens { get; set; }

        /// <summary>Gets or sets the input tokens in the range.</summary>
        public long InputTokens { get; set; }

        /// <summary>Gets or sets the output tokens in the range.</summary>
        public long OutputTokens { get; set; }

        /// <summary>Gets or sets the number of requests in the range answered from the FAQ.</summary>
        public long FaqAnswerCount { get; set; }

        /// <summary>Gets or sets the sum of the model tokens those FAQ answers are estimated to have saved.</summary>
        public long SavedTokens { get; set; }

        /// <summary>Gets or sets the thumbs up the customer's answers received in the range.</summary>
        public long ThumbsUp { get; set; }

        /// <summary>Gets or sets the thumbs down the customer's answers received in the range.</summary>
        public long ThumbsDown { get; set; }

        /// <summary>Gets or sets a value indicating whether the customer has a usable key (an active own key, or an active platform key it is linked to).</summary>
        public bool HasKey { get; set; }

        /// <summary>Gets or sets the token limit of the key that serves the default model; null for no limit.</summary>
        public long? TokenLimit { get; set; }

        /// <summary>Gets or sets the period of that limit: 1 total, 2 monthly; null when there is no limit.</summary>
        public int? LimitPeriod { get; set; }

        /// <summary>Gets or sets the tokens that key used in the limit period.</summary>
        public long TokensUsed { get; set; }

        /// <summary>Gets or sets the tokens left on that key; null for no limit.</summary>
        public long? TokensRemaining { get; set; }

        /// <summary>Gets or sets the time of the customer's latest request, all time (UTC); null when it never made one.</summary>
        public DateTime? LastUsedAt { get; set; }
    }

    /// <summary>
    /// One page of the AI Customer Report: the customers of the page and the totals of all matching customers.
    /// </summary>
    public class AICustomerReportPageResult: PagedResult<AICustomerReportResult>
    {
        /// <summary>
        /// Gets or sets the totals of every matching customer, not only of the page.
        /// </summary>
        public AICustomerReportTotalsResult Totals { get; set; } = new();
    }
}
