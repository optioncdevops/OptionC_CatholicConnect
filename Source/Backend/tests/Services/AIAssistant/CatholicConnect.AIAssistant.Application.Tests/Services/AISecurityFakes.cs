namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAISecurityRepository: it answers with configured values, remembers the inputs and throws when told to.
    /// </summary>
    public sealed class FakeAISecurityRepository: IAISecurityRepository
    {
        /// <summary>Gets or sets the list page the read returns.</summary>
        public PagedResult<AISecurityEventListResult> Page { get; set; } = new() { Items = [new AISecurityEventListResult { Id = 1, Portal = "parish", Category = 1, Severity = 3 }], TotalCount = 1, PageNumber = 1, PageSize = 20 };

        /// <summary>Gets or sets the summary the read returns.</summary>
        public AISecuritySummaryResult Summary { get; set; } = new() { Total = 4, Unreviewed = 3, High = 2, Medium = 1, Low = 1 };

        /// <summary>Gets or sets the outcome of a review.</summary>
        public AIRowsAffectedResult Reviewed { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last list query.</summary>
        public AISecurityEventQueryDTO? ListQuery { get; private set; }

        /// <summary>Gets the last summary query.</summary>
        public AISecuritySummaryQueryDTO? SummaryQuery { get; private set; }

        /// <summary>Gets the input of the last review.</summary>
        public AISecurityReviewDTO? ReviewInput { get; private set; }

        /// <summary>
        /// Remembers the query and returns the configured page, or throws.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AISecurityEventListResult>> GetAISecurityEventListAsync(AISecurityEventQueryDTO query)
        {
            ListQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Page);
        }

        /// <summary>
        /// Remembers the query and returns the configured summary, or throws.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured summary.</returns>
        public Task<AISecuritySummaryResult> GetAISecuritySummaryAsync(AISecuritySummaryQueryDTO query)
        {
            SummaryQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Summary);
        }

        /// <summary>
        /// Remembers the input and returns the configured outcome, or throws.
        /// </summary>
        /// <param name="input">The review.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> ReviewAISecurityEventAsync(AISecurityReviewDTO input)
        {
            ReviewInput = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Reviewed);
        }
    }
}
