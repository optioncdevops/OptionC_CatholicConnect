namespace CatholicConnect.AIAssistant.Application.Contracts.AIKnowledge
{
    /// <summary>
    /// Service contract of the AI Knowledge page of the Acutis portal: review, edit and publish the knowledge catalog the assistant learns each portal from. Acts as the business-logic layer between
    /// AIKnowledgeController and IAIKnowledgeRepository. The staff user of every change is the signed-in user, never a value of the request.
    /// </summary>
    public interface IAIKnowledgeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the knowledge versions.
        /// </summary>
        /// <param name="query">The portal, status and version filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgeVersionResult.</returns>
        Task<ResultArgs> GetAIKnowledgeVersionListAsync(AIKnowledgeVersionQueryDTO query);

        /// <summary>
        /// Returns one page of the pages of a version.
        /// </summary>
        /// <param name="query">The version, the parent filter and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgePageResult.</returns>
        Task<ResultArgs> GetAIKnowledgePageListAsync(AIKnowledgePageQueryDTO query);

        /// <summary>
        /// Returns one page of a version with its fields, actions, file rules and related pages.
        /// </summary>
        /// <param name="key">The version and the page code.</param>
        /// <returns>ResultArgs containing the AIKnowledgePageFullResult, or NotFound.</returns>
        Task<ResultArgs> GetAIKnowledgePageByIdAsync(AIKnowledgePageKeyDTO key);

        /// <summary>
        /// Returns the differences between a version and the Published version of its portal.
        /// </summary>
        /// <param name="query">The version and the paging columns.</param>
        /// <returns>ResultArgs containing the AIKnowledgeDiffResult, or NotFound.</returns>
        Task<ResultArgs> GetAIKnowledgeDiffAsync(AIKnowledgeDiffQueryDTO query);

        /// <summary>
        /// Returns the lines of the pack of one page that differ from the Published page.
        /// </summary>
        /// <param name="key">The version and the page code.</param>
        /// <returns>ResultArgs containing the list of AIKnowledgeLineResult.</returns>
        Task<ResultArgs> GetAIKnowledgePageChangedLinesAsync(AIKnowledgePageKeyDTO key);

        /// <summary>
        /// Returns one page of the glossary of a version, or of the Published version of a portal.
        /// </summary>
        /// <param name="query">The version or portal and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgeTermResult.</returns>
        Task<ResultArgs> GetAIKnowledgeGlossaryListAsync(AIKnowledgeGlossaryQueryDTO query);

        /// <summary>
        /// Returns the freshness summary of every active portal.
        /// </summary>
        /// <returns>ResultArgs containing the list of AIKnowledgeFreshnessSummaryResult.</returns>
        Task<ResultArgs> GetAIKnowledgeFreshnessAsync();

        /// <summary>
        /// Returns one page of the pages that are out of date (uncovered, orphaned, thin).
        /// </summary>
        /// <param name="query">The portal and kind filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKnowledgeFreshnessItemResult.</returns>
        Task<ResultArgs> GetAIKnowledgeFreshnessListAsync(AIKnowledgeFreshnessQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Draft for a portal, empty or as a copy of the Published version.
        /// </summary>
        /// <param name="input">The portal, the build label and whether to copy the Published version.</param>
        /// <returns>ResultArgs with the new version (Created), or NotFound or Conflict.</returns>
        Task<ResultArgs> CreateAIKnowledgeDraftAsync(AIKnowledgeDraftDTO input);

        /// <summary>
        /// Adds or changes one glossary term of a Draft.
        /// </summary>
        /// <param name="input">The Draft and the term.</param>
        /// <returns>ResultArgs with the outcome (Created), or NotFound or Conflict.</returns>
        Task<ResultArgs> SaveAIKnowledgeTermAsync(AIKnowledgeTermDTO input);

        /// <summary>
        /// Publishes a Draft.
        /// </summary>
        /// <param name="input">The Draft.</param>
        /// <returns>ResultArgs with the published version (Success), or NotFound, Conflict or BadRequest with the problems.</returns>
        Task<ResultArgs> PublishAIKnowledgeVersionAsync(AIKnowledgeVersionIdDTO input);

        /// <summary>
        /// Discards a Draft.
        /// </summary>
        /// <param name="input">The Draft.</param>
        /// <returns>ResultArgs with the outcome (Success), or NotFound or Conflict.</returns>
        Task<ResultArgs> DiscardAIKnowledgeDraftAsync(AIKnowledgeVersionIdDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Edits the staff text of one page of a Draft.
        /// </summary>
        /// <param name="input">The page and its new texts.</param>
        /// <returns>ResultArgs with the outcome (Success), or NotFound or Conflict.</returns>
        Task<ResultArgs> UpdateAIKnowledgePageAsync(AIKnowledgePageUpdateDTO input);

        /// <summary>
        /// Changes the sensitivity of one field of a Draft page.
        /// </summary>
        /// <param name="input">The field and its new sensitivity.</param>
        /// <returns>ResultArgs with the outcome (Success), or NotFound or Conflict.</returns>
        Task<ResultArgs> UpdateAIKnowledgeFieldSensitivityAsync(AIKnowledgeFieldSensitivityDTO input);

        #endregion PUT Methods
    }
}
