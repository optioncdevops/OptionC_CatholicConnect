namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAIUsageRepository: it counts the calls, remembers the last queries and answers with configured pages; it throws when told to.
    /// </summary>
    public sealed class FakeAIUsageRepository: IAIUsageRepository
    {
        /// <summary>Gets or sets the usage page.</summary>
        public PagedResult<AIUsageResult> Page { get; set; } = new() { Items = [new AIUsageResult { Id = 1, AccountId = 5, WeightedTokens = 120 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the summary page.</summary>
        public AIUsageSummaryPageResult Summary { get; set; } = new() { Items = [new AIUsageSummaryResult { AccountId = 5, Requests = 2 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the query of the last list call as the repository received it.</summary>
        public AIUsageQueryDTO? ListQuery { get; private set; }

        /// <summary>Gets the query of the last summary call as the repository received it.</summary>
        public AIUsageSummaryQueryDTO? SummaryQuery { get; private set; }

        /// <summary>
        /// Remembers the query and returns the configured page.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIUsageResult>> GetAIUsageListAsync(AIUsageQueryDTO query)
        {
            Calls++;
            ListQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Page);
        }

        /// <summary>
        /// Remembers the query and returns the configured summary.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured summary.</returns>
        public Task<AIUsageSummaryPageResult> GetAIUsageSummaryAsync(AIUsageSummaryQueryDTO query)
        {
            Calls++;
            SummaryQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Summary);
        }
    }

    /// <summary>
    /// A fake IAIProviderRepository: it counts the calls, remembers the last inputs and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAIProviderRepository: IAIProviderRepository
    {
        /// <summary>Gets or sets the provider the read by id returns; null means it does not exist.</summary>
        public AIProviderBaseResult? Provider { get; set; } = new() { Id = 1, Code = "anthropic", Name = "Anthropic", Kind = AIProviderKind.Anthropic, IsActive = true };

        /// <summary>Gets or sets the outcome of an add (model, price, weight).</summary>
        public AIIdResult Added { get; set; } = new() { Id = 12 };

        /// <summary>Gets or sets the outcome of an update (provider, model).</summary>
        public AIRowsAffectedResult Changed { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last provider update.</summary>
        public AIProviderUpdateDTO? ProviderInput { get; private set; }

        /// <summary>Gets the input of the last model add.</summary>
        public AIModelDTO? ModelInput { get; private set; }

        /// <summary>
        /// Returns the configured list.
        /// </summary>
        /// <returns>An empty list.</returns>
        public Task<List<AIProviderCatalogResult>> GetAIProviderCatalogListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult<List<AIProviderCatalogResult>>([new AIProviderCatalogResult { Id = 1, ModelCount = 2 }]);
        }

        /// <summary>
        /// Returns the configured provider.
        /// </summary>
        /// <param name="id">The provider id.</param>
        /// <returns>The configured provider.</returns>
        public Task<AIProviderBaseResult?> GetAIProviderByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Provider);
        }

        /// <summary>
        /// Returns a list.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>A list of one model.</returns>
        public Task<List<AIModelResult>> GetAIModelListAsync(AIModelQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult<List<AIModelResult>>([new AIModelResult { Id = 4, ModelCode = "model-x" }]);
        }

        /// <summary>
        /// Returns a list.
        /// </summary>
        /// <returns>A list of one weight row.</returns>
        public Task<List<AITokenWeightResult>> GetAITokenWeightListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult<List<AITokenWeightResult>>([new AITokenWeightResult { Id = 1, InputWeight = 1 }]);
        }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIIdResult> SaveAIModelAsync(AIModelDTO input)
        {
            Calls++;
            ModelInput = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Added);
        }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIProviderAsync(AIProviderUpdateDTO input)
        {
            Calls++;
            ProviderInput = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Changed);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIModelAsync(AIModelUpdateDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Changed);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIIdResult> UpdateAITokenWeightAsync(AITokenWeightDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Added);
        }

        /// <summary>Gets or sets the outcome of the provider add.</summary>
        public AIIdResult ProviderAdded { get; set; } = new() { Id = 5 };

        /// <summary>Gets the input of the last provider add.</summary>
        public AIProviderAddDTO? AddedProvider { get; private set; }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIIdResult> AddAIProviderAsync(AIProviderAddDTO input)
        {
            AddedProvider = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(ProviderAdded);
        }
    }

    /// <summary>
    /// A fake IAIRetentionRepository: it counts the calls per step, remembers the batch input and can fail one step.
    /// </summary>
    public sealed class FakeAIRetentionRepository: IAIRetentionRepository
    {
        /// <summary>Gets or sets a value indicating whether the chat text step throws.</summary>
        public bool ChatThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether the history step throws.</summary>
        public bool HistoryThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether the question sample step throws.</summary>
        public bool SamplesThrow { get; set; }

        /// <summary>Gets or sets a value indicating whether the promoted Draft step throws.</summary>
        public bool PromotedThrow { get; set; }

        /// <summary>Gets or sets a value indicating whether the single-ask statistics step throws.</summary>
        public bool SingletonsThrow { get; set; }

        /// <summary>Gets or sets a value indicating whether the security event step throws.</summary>
        public bool SecurityEventsThrow { get; set; }

        /// <summary>Gets the number of security event calls.</summary>
        public int SecurityEventCalls { get; private set; }

        /// <summary>Gets the number of promoted Draft calls.</summary>
        public int PromotedCalls { get; private set; }

        /// <summary>Gets the number of single-ask statistics calls.</summary>
        public int SingletonCalls { get; private set; }

        /// <summary>Gets the number of question sample calls.</summary>
        public int SampleCalls { get; private set; }

        /// <summary>Gets the number of chat text calls.</summary>
        public int ChatCalls { get; private set; }

        /// <summary>Gets the number of history calls.</summary>
        public int HistoryCalls { get; private set; }

        /// <summary>Gets the batch input of the last call.</summary>
        public AIRetentionBatchDTO? Batch { get; private set; }

        /// <summary>
        /// Counts the call and returns counts.
        /// </summary>
        /// <param name="input">The batch input.</param>
        /// <returns>Fixed counts.</returns>
        public Task<AIChatRetentionResult> PurgeAIChatTextAsync(AIRetentionBatchDTO input)
        {
            ChatCalls++;
            Batch = input;
            return ChatThrows ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AIChatRetentionResult { MessagesDeleted = 5, TitlesCleared = 2, ConversationsDeleted = 1, RetentionDays = 90 });
        }

        /// <summary>
        /// Counts the call and returns counts.
        /// </summary>
        /// <param name="input">The batch input.</param>
        /// <returns>Fixed counts.</returns>
        public Task<AIHistoryRetentionResult> PurgeAIHistoryAsync(AIRetentionBatchDTO input)
        {
            HistoryCalls++;
            Batch = input;
            return HistoryThrows ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AIHistoryRetentionResult { KeyEventsDeleted = 3, AccountEventsDeleted = 4, AuditRowsDeleted = 6, RetentionYears = 7 });
        }

        /// <summary>
        /// Counts the call and returns counts.
        /// </summary>
        /// <param name="input">The batch input.</param>
        /// <returns>Fixed counts.</returns>
        public Task<AIQuestionRetentionResult> PurgeAIQuestionSamplesAsync(AIRetentionBatchDTO input)
        {
            SampleCalls++;
            Batch = input;
            return SamplesThrow ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AIQuestionRetentionResult { SamplesCleared = 8, RetentionDays = 90 });
        }

        /// <summary>
        /// Counts the call and returns counts.
        /// </summary>
        /// <param name="input">The batch input.</param>
        /// <returns>Fixed counts.</returns>
        public Task<AIPromotedDraftRetentionResult> PurgeAIPromotedDraftsAsync(AIRetentionBatchDTO input)
        {
            PromotedCalls++;
            Batch = input;
            return PromotedThrow ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AIPromotedDraftRetentionResult { DraftsCleared = 4, RetentionDays = 90 });
        }

        /// <summary>
        /// Counts the call and returns counts.
        /// </summary>
        /// <param name="input">The batch input.</param>
        /// <returns>Fixed counts.</returns>
        public Task<AIQuestionSingletonRetentionResult> PurgeAIQuestionSingletonsAsync(AIRetentionBatchDTO input)
        {
            SingletonCalls++;
            Batch = input;
            return SingletonsThrow ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AIQuestionSingletonRetentionResult { RowsDeleted = 12, RetentionDays = 365 });
        }

        /// <summary>
        /// Counts the call, remembers the batch input and answers fixed counts, or throws when <see cref="SecurityEventsThrow"/> is set.
        /// </summary>
        /// <param name="input">The batch input.</param>
        /// <returns>Fixed counts.</returns>
        public Task<AISecurityEventRetentionResult> PurgeAISecurityEventsAsync(AIRetentionBatchDTO input)
        {
            SecurityEventCalls++;
            Batch = input;
            return SecurityEventsThrow ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AISecurityEventRetentionResult { RowsDeleted = 3, RetentionDays = 730 });
        }
    }
}
