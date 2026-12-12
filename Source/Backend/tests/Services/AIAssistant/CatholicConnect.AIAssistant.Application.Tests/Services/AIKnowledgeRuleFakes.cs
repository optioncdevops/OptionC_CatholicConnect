namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAIKnowledgeRepository: it counts the calls, remembers the last inputs and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAIKnowledgeRepository: IAIKnowledgeRepository
    {
        /// <summary>Gets or sets the version list the read returns; one version by default.</summary>
        public PagedResult<AIKnowledgeVersionResult> Versions { get; set; } = new() { Items = [new AIKnowledgeVersionResult { Id = 7, PortalCode = "diocese", VersionNumber = 2, Status = AIKnowledgeStatus.Draft }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the page list.</summary>
        public PagedResult<AIKnowledgePageResult> Pages { get; set; } = new() { Items = [new AIKnowledgePageResult { Id = 1, Code = "p" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the page the read by key returns; null means it does not exist.</summary>
        public AIKnowledgePageFullResult? Page { get; set; } = new() { Page = new AIKnowledgePageDetailResult { Id = 1, Code = "p", VersionStatus = AIKnowledgeStatus.Draft } };

        /// <summary>Gets or sets the diff.</summary>
        public AIKnowledgeDiffResult Diff { get; set; } = new() { Summary = new AIKnowledgeDiffSummaryResult { PagesChanged = 1 } };

        /// <summary>Gets or sets the changed lines.</summary>
        public List<AIKnowledgeLineResult> Lines { get; set; } = [new AIKnowledgeLineResult { Change = "Added", Line = "F|x" }];

        /// <summary>Gets or sets the glossary page.</summary>
        public PagedResult<AIKnowledgeTermResult> Terms { get; set; } = new() { Items = [new AIKnowledgeTermResult { TermEn = "Baptism", TermEs = "Bautismo" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the freshness summary rows.</summary>
        public List<AIKnowledgeFreshnessSummaryResult> Freshness { get; set; } = [new AIKnowledgeFreshnessSummaryResult { PortalCode = "diocese", PortalName = "Diocese portal", UncoveredCount = 2, OrphanedCount = 1, ThinCount = 3, FaqNeedsReviewCount = 4 }];

        /// <summary>Gets or sets the freshness findings page.</summary>
        public PagedResult<AIKnowledgeFreshnessItemResult> FreshnessItems { get; set; } = new() { Items = [new AIKnowledgeFreshnessItemResult { RowKey = "diocese:1:7", PortalCode = "diocese", Kind = AIKnowledgeFreshnessKind.Uncovered, KindName = "Uncovered" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the outcome of creating a Draft.</summary>
        public AIKnowledgeDraftResult Draft { get; set; } = new() { Id = 9, VersionNumber = 3 };

        /// <summary>Gets or sets the outcome of every change that answers a row count (term, discard, page, sensitivity).</summary>
        public AIRowsAffectedResult Changed { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets the outcome of a publish.</summary>
        public AIKnowledgePublishResult Published { get; set; } = new() { Id = 9, VersionNumber = 3, PreviousVersionId = 4, PageCount = 12, TermCount = 5 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last version query as the repository received it.</summary>
        public AIKnowledgeVersionQueryDTO? VersionQuery { get; private set; }

        /// <summary>Gets the last glossary query as the repository received it.</summary>
        public AIKnowledgeGlossaryQueryDTO? GlossaryQuery { get; private set; }

        /// <summary>Gets the last freshness list query as the repository received it.</summary>
        public AIKnowledgeFreshnessQueryDTO? FreshnessQuery { get; private set; }

        /// <summary>Gets the input of the last Draft creation.</summary>
        public AIKnowledgeDraftDTO? DraftInput { get; private set; }

        /// <summary>Gets the input of the last term save.</summary>
        public AIKnowledgeTermDTO? TermInput { get; private set; }

        /// <summary>Gets the input of the last page edit.</summary>
        public AIKnowledgePageUpdateDTO? PageInput { get; private set; }

        /// <summary>
        /// Records the call and throws when told to.
        /// </summary>
        /// <param name="method">The method name.</param>
        private void Record(string method)
        {
            Calls.Add(method);
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>Returns the configured versions.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIKnowledgeVersionResult>> GetAIKnowledgeVersionListAsync(AIKnowledgeVersionQueryDTO query)
        {
            Record(nameof(GetAIKnowledgeVersionListAsync));
            VersionQuery = query;
            return Task.FromResult(Versions);
        }

        /// <summary>Returns the configured pages.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIKnowledgePageResult>> GetAIKnowledgePageListAsync(AIKnowledgePageQueryDTO query)
        {
            Record(nameof(GetAIKnowledgePageListAsync));
            return Task.FromResult(Pages);
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured page.</returns>
        public Task<AIKnowledgePageFullResult?> GetAIKnowledgePageByIdAsync(AIKnowledgePageKeyDTO key)
        {
            Record(nameof(GetAIKnowledgePageByIdAsync));
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured diff.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured diff.</returns>
        public Task<AIKnowledgeDiffResult> GetAIKnowledgeDiffAsync(AIKnowledgeDiffQueryDTO query)
        {
            Record(nameof(GetAIKnowledgeDiffAsync));
            return Task.FromResult(Diff);
        }

        /// <summary>Returns the configured lines.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured lines.</returns>
        public Task<List<AIKnowledgeLineResult>> GetAIKnowledgePageChangedLinesAsync(AIKnowledgePageKeyDTO key)
        {
            Record(nameof(GetAIKnowledgePageChangedLinesAsync));
            return Task.FromResult(Lines);
        }

        /// <summary>Returns the configured glossary.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIKnowledgeTermResult>> GetAIKnowledgeGlossaryListAsync(AIKnowledgeGlossaryQueryDTO query)
        {
            Record(nameof(GetAIKnowledgeGlossaryListAsync));
            GlossaryQuery = query;
            return Task.FromResult(Terms);
        }

        /// <summary>Returns the configured freshness summary.</summary>
        /// <returns>The configured rows.</returns>
        public Task<List<AIKnowledgeFreshnessSummaryResult>> GetAIKnowledgeFreshnessAsync()
        {
            Record(nameof(GetAIKnowledgeFreshnessAsync));
            return Task.FromResult(Freshness);
        }

        /// <summary>Returns the configured freshness findings and remembers the query.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIKnowledgeFreshnessItemResult>> GetAIKnowledgeFreshnessListAsync(AIKnowledgeFreshnessQueryDTO query)
        {
            Record(nameof(GetAIKnowledgeFreshnessListAsync));
            FreshnessQuery = query;
            return Task.FromResult(FreshnessItems);
        }

        /// <summary>Remembers the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIKnowledgeDraftResult> CreateAIKnowledgeDraftAsync(AIKnowledgeDraftDTO input)
        {
            Record(nameof(CreateAIKnowledgeDraftAsync));
            DraftInput = input;
            return Task.FromResult(Draft);
        }

        /// <summary>Remembers the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> SaveAIKnowledgeTermAsync(AIKnowledgeTermDTO input)
        {
            Record(nameof(SaveAIKnowledgeTermAsync));
            TermInput = input;
            return Task.FromResult(Changed);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIKnowledgePublishResult> PublishAIKnowledgeVersionAsync(AIKnowledgeVersionIdDTO input)
        {
            Record(nameof(PublishAIKnowledgeVersionAsync));
            return Task.FromResult(Published);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> DiscardAIKnowledgeDraftAsync(AIKnowledgeVersionIdDTO input)
        {
            Record(nameof(DiscardAIKnowledgeDraftAsync));
            return Task.FromResult(Changed);
        }

        /// <summary>Remembers the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIKnowledgePageAsync(AIKnowledgePageUpdateDTO input)
        {
            Record(nameof(UpdateAIKnowledgePageAsync));
            PageInput = input;
            return Task.FromResult(Changed);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIKnowledgeFieldSensitivityAsync(AIKnowledgeFieldSensitivityDTO input)
        {
            Record(nameof(UpdateAIKnowledgeFieldSensitivityAsync));
            return Task.FromResult(Changed);
        }
    }

    /// <summary>
    /// A fake IAIRuleRepository: it counts the calls, remembers the last inputs and answers with configured values; it throws when told to. It has no delete method because the contract has none.
    /// </summary>
    public sealed class FakeAIRuleRepository: IAIRuleRepository
    {
        /// <summary>Gets or sets the rule list.</summary>
        public PagedResult<AIRuleBaseResult> Rules { get; set; } = new() { Items = [new AIRuleBaseResult { Id = 1, Code = "NO_PERMANENT_DELETE", IsLocked = true, IsActive = true }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the rule the read by id returns; null means it does not exist.</summary>
        public AIRuleResult? Rule { get; set; } = new() { Id = 1, Code = "NO_PERMANENT_DELETE", IsLocked = true };

        /// <summary>Gets or sets the history page.</summary>
        public PagedResult<AIRuleHistoryResult> History { get; set; } = new() { Items = [new AIRuleHistoryResult { Id = 1, EventType = "Seeded" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the rules pack.</summary>
        public AIRulesPackResult Pack { get; set; } = new() { RuleCount = 9, PackText = "R|L|X|deny|action|-|Never.", PackTokenEstimate = 7 };

        /// <summary>Gets or sets the outcome of an add.</summary>
        public AIIdResult Added { get; set; } = new() { Id = 12 };

        /// <summary>Gets or sets the outcome of an update or a status change.</summary>
        public AIRowsAffectedResult Changed { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last list query as the repository received it.</summary>
        public AIRuleQueryDTO? ListQuery { get; private set; }

        /// <summary>Gets the input of the last add.</summary>
        public AIRuleDTO? AddedInput { get; private set; }

        /// <summary>Gets the input of the last update.</summary>
        public AIRuleUpdateDTO? UpdatedInput { get; private set; }

        /// <summary>
        /// Records the call and throws when told to.
        /// </summary>
        /// <param name="method">The method name.</param>
        private void Record(string method)
        {
            Calls.Add(method);
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>Returns the configured rules.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIRuleBaseResult>> GetAIRuleListAsync(AIRuleQueryDTO query)
        {
            Record(nameof(GetAIRuleListAsync));
            ListQuery = query;
            return Task.FromResult(Rules);
        }

        /// <summary>Returns the configured rule.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured rule.</returns>
        public Task<AIRuleResult?> GetAIRuleByIdAsync(AIRuleIdDTO input)
        {
            Record(nameof(GetAIRuleByIdAsync));
            return Task.FromResult(Rule);
        }

        /// <summary>Returns the configured history.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIRuleHistoryResult>> GetAIRuleHistoryListAsync(AIRuleHistoryQueryDTO query)
        {
            Record(nameof(GetAIRuleHistoryListAsync));
            return Task.FromResult(History);
        }

        /// <summary>Returns the configured pack.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured pack.</returns>
        public Task<AIRulesPackResult> GetAIRulesPackAsync(AIRulesPackQueryDTO query)
        {
            Record(nameof(GetAIRulesPackAsync));
            return Task.FromResult(Pack);
        }

        /// <summary>Remembers the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIIdResult> SaveAIRuleAsync(AIRuleDTO input)
        {
            Record(nameof(SaveAIRuleAsync));
            AddedInput = input;
            return Task.FromResult(Added);
        }

        /// <summary>Remembers the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIRuleAsync(AIRuleUpdateDTO input)
        {
            Record(nameof(UpdateAIRuleAsync));
            UpdatedInput = input;
            return Task.FromResult(Changed);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIRuleStatusAsync(AIRuleStatusDTO input)
        {
            Record(nameof(UpdateAIRuleStatusAsync));
            return Task.FromResult(Changed);
        }
    }
}
