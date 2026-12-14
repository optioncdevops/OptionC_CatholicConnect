namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIKnowledge
{
    /// <summary>
    /// Data access of the AI Knowledge page of the Acutis portal: AIAssistant.usp_Knowledge_Manage through Dapper. The staff user of every change is the signed-in user, never a value of the request.
    /// </summary>
    public interface IAIKnowledgeRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the knowledge versions and the total count (ActionId 10, one round trip).
        /// </summary>
        /// <param name="query">The portal, status and version filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIKnowledgeVersionResult>> GetAIKnowledgeVersionListAsync(AIKnowledgeVersionQueryDTO query);

        /// <summary>
        /// Returns one page of the pages of a version and the total count (ActionId 11, one round trip).
        /// </summary>
        /// <param name="query">The version, the parent filter and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIKnowledgePageResult>> GetAIKnowledgePageListAsync(AIKnowledgePageQueryDTO query);

        /// <summary>
        /// Returns one page of a version with its fields, actions, file rules and related pages (ActionId 16, five result sets in one round trip).
        /// </summary>
        /// <param name="key">The version and the page code.</param>
        /// <returns>The page with everything under it, or null when the version or the page does not exist.</returns>
        Task<AIKnowledgePageFullResult?> GetAIKnowledgePageByIdAsync(AIKnowledgePageKeyDTO key);

        /// <summary>
        /// Returns the differences between a version and the Published version of its portal: the counts, one page of the changed pages and the total count (ActionId 7, one round trip).
        /// </summary>
        /// <param name="query">The version and the paging columns.</param>
        /// <returns>The counts and the page of changed pages.</returns>
        Task<AIKnowledgeDiffResult> GetAIKnowledgeDiffAsync(AIKnowledgeDiffQueryDTO query);

        /// <summary>
        /// Returns the lines of the pack of one page that differ from the Published page (ActionId 14).
        /// </summary>
        /// <param name="key">The version and the page code.</param>
        /// <returns>The added and removed lines.</returns>
        Task<List<AIKnowledgeLineResult>> GetAIKnowledgePageChangedLinesAsync(AIKnowledgePageKeyDTO key);

        /// <summary>
        /// Returns one page of the glossary and the total count (ActionId 13, one round trip).
        /// </summary>
        /// <param name="query">The version or portal and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIKnowledgeTermResult>> GetAIKnowledgeGlossaryListAsync(AIKnowledgeGlossaryQueryDTO query);

        /// <summary>
        /// Returns the freshness summary of every active portal: how far the live menu and the FAQ are ahead of the Published catalog (usp_Knowledge_Freshness ActionId 1, read only).
        /// </summary>
        /// <returns>One row per active portal.</returns>
        Task<List<AIKnowledgeFreshnessSummaryResult>> GetAIKnowledgeFreshnessAsync();

        /// <summary>
        /// Returns one page of the freshness findings and the total count (usp_Knowledge_Freshness ActionId 2, read only, one round trip).
        /// </summary>
        /// <param name="query">The portal and kind filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIKnowledgeFreshnessItemResult>> GetAIKnowledgeFreshnessListAsync(AIKnowledgeFreshnessQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Draft for a portal, empty (ActionId 1) or as a copy of the Published version (ActionId 15).
        /// </summary>
        /// <param name="input">The portal, the build label and whether to copy the Published version.</param>
        /// <returns>The new version, or a negative identifier.</returns>
        Task<AIKnowledgeDraftResult> CreateAIKnowledgeDraftAsync(AIKnowledgeDraftDTO input);

        /// <summary>
        /// Adds or changes one glossary term of a Draft (ActionId 5).
        /// </summary>
        /// <param name="input">The Draft and the term.</param>
        /// <returns>The number of terms written, or -1 when the version is not a Draft.</returns>
        Task<AIRowsAffectedResult> SaveAIKnowledgeTermAsync(AIKnowledgeTermDTO input);

        /// <summary>
        /// Publishes a Draft (ActionId 8, the staff user is the signed-in user).
        /// </summary>
        /// <param name="input">The Draft.</param>
        /// <returns>The published version, or a negative identifier with the problems that stopped it.</returns>
        Task<AIKnowledgePublishResult> PublishAIKnowledgeVersionAsync(AIKnowledgeVersionIdDTO input);

        /// <summary>
        /// Discards a Draft (ActionId 12, the staff user is the signed-in user).
        /// </summary>
        /// <param name="input">The Draft.</param>
        /// <returns>1, or -1 when the version is not a Draft.</returns>
        Task<AIRowsAffectedResult> DiscardAIKnowledgeDraftAsync(AIKnowledgeVersionIdDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Edits the staff text of one page of a Draft (ActionId 17, the staff user is the signed-in user).
        /// </summary>
        /// <param name="input">The page and its new texts.</param>
        /// <returns>1, -1 when the version is not a Draft, -2 when the page does not exist.</returns>
        Task<AIRowsAffectedResult> UpdateAIKnowledgePageAsync(AIKnowledgePageUpdateDTO input);

        /// <summary>
        /// Changes the sensitivity of one field of a Draft page (ActionId 18, the staff user is the signed-in user).
        /// </summary>
        /// <param name="input">The field and its new sensitivity.</param>
        /// <returns>1, 0 when it already had that value, -1 not a Draft, -2 no such page or field, -3 an invalid value.</returns>
        Task<AIRowsAffectedResult> UpdateAIKnowledgeFieldSensitivityAsync(AIKnowledgeFieldSensitivityDTO input);

        #endregion PUT Methods
    }
}
