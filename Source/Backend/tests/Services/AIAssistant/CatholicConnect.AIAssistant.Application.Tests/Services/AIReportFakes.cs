namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAICustomerReportRepository: it answers with a configured page, remembers the query and throws when told to.
    /// </summary>
    public sealed class FakeAICustomerReportRepository: IAICustomerReportRepository
    {
        /// <summary>Gets or sets the page the read returns.</summary>
        public AICustomerReportPageResult Page { get; set; } = new()
        {
            Items = [new AICustomerReportResult { AccountId = 7, TenantType = 2, CustomerName = "St Mary", DioceseName = "Central", IsEnabled = true, Requests = 4, WeightedTokens = 120 }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 20,
            Totals = new AICustomerReportTotalsResult { CustomerCount = 1, EnabledCount = 1, WithUsageCount = 1, Requests = 4, WeightedTokens = 120 }
        };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last query.</summary>
        public AICustomerReportQueryDTO? Query { get; private set; }

        /// <summary>
        /// Remembers the query and returns the configured page, or throws.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<AICustomerReportPageResult> GetAICustomerReportAsync(AICustomerReportQueryDTO query)
        {
            Query = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Page);
        }
    }

    /// <summary>
    /// A fake IAIFeedbackRepository: it answers with configured values, remembers the queries and throws when told to.
    /// </summary>
    public sealed class FakeAIFeedbackRepository: IAIFeedbackRepository
    {
        /// <summary>Gets or sets the summary the read returns.</summary>
        public AIFeedbackSummaryResult Summary { get; set; } = new() { TotalRatings = 3, ThumbsUp = 2, ThumbsDown = 1, HelpfulRatio = 0.6667m, ByPortal = [new AIFeedbackPortalResult { Portal = "parish", ThumbsUp = 2, ThumbsDown = 1 }] };

        /// <summary>Gets or sets the ratings page the read returns.</summary>
        public PagedResult<AIFeedbackListResult> ListPage { get; set; } = new() { Items = [new AIFeedbackListResult { Id = 1, Rating = 2, Portal = "parish", AnswerSource = 1 }], TotalCount = 1, PageNumber = 1, PageSize = 20 };

        /// <summary>Gets or sets the question page the read returns.</summary>
        public PagedResult<AIFeedbackQuestionResult> QuestionPage { get; set; } = new() { Items = [new AIFeedbackQuestionResult { Id = 2, Portal = "diocese", Language = "en", ThumbsDownCount = 3, Status = 2 }], TotalCount = 1, PageNumber = 1, PageSize = 20 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last summary query.</summary>
        public AIFeedbackSummaryQueryDTO? SummaryQuery { get; private set; }

        /// <summary>Gets the last ratings list query.</summary>
        public AIFeedbackListQueryDTO? ListQuery { get; private set; }

        /// <summary>Gets the last question list query.</summary>
        public AIFeedbackQuestionListQueryDTO? QuestionQuery { get; private set; }

        /// <summary>
        /// Remembers the query and returns the configured summary, or throws.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured summary.</returns>
        public Task<AIFeedbackSummaryResult> GetAIFeedbackSummaryAsync(AIFeedbackSummaryQueryDTO query)
        {
            SummaryQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Summary);
        }

        /// <summary>
        /// Remembers the query and returns the configured ratings page, or throws.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIFeedbackListResult>> GetAIFeedbackListAsync(AIFeedbackListQueryDTO query)
        {
            ListQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(ListPage);
        }

        /// <summary>
        /// Remembers the query and returns the configured question page, or throws.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIFeedbackQuestionResult>> GetAIFeedbackQuestionListAsync(AIFeedbackQuestionListQueryDTO query)
        {
            QuestionQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(QuestionPage);
        }
    }
}
