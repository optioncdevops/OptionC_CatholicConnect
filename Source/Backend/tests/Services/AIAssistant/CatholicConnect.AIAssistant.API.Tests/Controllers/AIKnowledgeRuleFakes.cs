namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// A fake IAIKnowledgeService for the controller tests.
    /// </summary>
    public sealed class FakeAIKnowledgeService: FakeServiceBase, IAIKnowledgeService
    {
        /// <summary>Records a version list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgeVersionListAsync(AIKnowledgeVersionQueryDTO query)
        {
            return Record(nameof(GetAIKnowledgeVersionListAsync), query);
        }

        /// <summary>Records a page list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgePageListAsync(AIKnowledgePageQueryDTO query)
        {
            return Record(nameof(GetAIKnowledgePageListAsync), query);
        }

        /// <summary>Records a page read.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgePageByIdAsync(AIKnowledgePageKeyDTO key)
        {
            return Record(nameof(GetAIKnowledgePageByIdAsync), key);
        }

        /// <summary>Records a diff read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgeDiffAsync(AIKnowledgeDiffQueryDTO query)
        {
            return Record(nameof(GetAIKnowledgeDiffAsync), query);
        }

        /// <summary>Records a changed lines read.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgePageChangedLinesAsync(AIKnowledgePageKeyDTO key)
        {
            return Record(nameof(GetAIKnowledgePageChangedLinesAsync), key);
        }

        /// <summary>Records a glossary read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgeGlossaryListAsync(AIKnowledgeGlossaryQueryDTO query)
        {
            return Record(nameof(GetAIKnowledgeGlossaryListAsync), query);
        }

        /// <summary>Records a freshness summary read.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgeFreshnessAsync()
        {
            return Record(nameof(GetAIKnowledgeFreshnessAsync), new object());
        }

        /// <summary>Records a freshness list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKnowledgeFreshnessListAsync(AIKnowledgeFreshnessQueryDTO query)
        {
            return Record(nameof(GetAIKnowledgeFreshnessListAsync), query);
        }

        /// <summary>Records a Draft creation.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAIKnowledgeDraftAsync(AIKnowledgeDraftDTO input)
        {
            return Record(nameof(CreateAIKnowledgeDraftAsync), input);
        }

        /// <summary>Records a term save.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAIKnowledgeTermAsync(AIKnowledgeTermDTO input)
        {
            return Record(nameof(SaveAIKnowledgeTermAsync), input);
        }

        /// <summary>Records a publish.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PublishAIKnowledgeVersionAsync(AIKnowledgeVersionIdDTO input)
        {
            return Record(nameof(PublishAIKnowledgeVersionAsync), input);
        }

        /// <summary>Records a discard.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DiscardAIKnowledgeDraftAsync(AIKnowledgeVersionIdDTO input)
        {
            return Record(nameof(DiscardAIKnowledgeDraftAsync), input);
        }

        /// <summary>Records a page edit.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIKnowledgePageAsync(AIKnowledgePageUpdateDTO input)
        {
            return Record(nameof(UpdateAIKnowledgePageAsync), input);
        }

        /// <summary>Records a sensitivity change.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIKnowledgeFieldSensitivityAsync(AIKnowledgeFieldSensitivityDTO input)
        {
            return Record(nameof(UpdateAIKnowledgeFieldSensitivityAsync), input);
        }
    }

    /// <summary>
    /// A fake IAIRuleService for the controller tests.
    /// </summary>
    public sealed class FakeAIRuleService: FakeServiceBase, IAIRuleService
    {
        /// <summary>Records a rule list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIRuleListAsync(AIRuleQueryDTO query)
        {
            return Record(nameof(GetAIRuleListAsync), query);
        }

        /// <summary>Records a rule read.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIRuleByIdAsync(AIRuleIdDTO input)
        {
            return Record(nameof(GetAIRuleByIdAsync), input);
        }

        /// <summary>Records a history read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIRuleHistoryListAsync(AIRuleHistoryQueryDTO query)
        {
            return Record(nameof(GetAIRuleHistoryListAsync), query);
        }

        /// <summary>Records a pack read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIRulesPackAsync(AIRulesPackQueryDTO query)
        {
            return Record(nameof(GetAIRulesPackAsync), query);
        }

        /// <summary>Records a rule add.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAIRuleAsync(AIRuleDTO input)
        {
            return Record(nameof(SaveAIRuleAsync), input);
        }

        /// <summary>Records a rule update.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIRuleAsync(AIRuleUpdateDTO input)
        {
            return Record(nameof(UpdateAIRuleAsync), input);
        }

        /// <summary>Records a status change.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIRuleStatusAsync(AIRuleStatusDTO input)
        {
            return Record(nameof(UpdateAIRuleStatusAsync), input);
        }
    }
}
