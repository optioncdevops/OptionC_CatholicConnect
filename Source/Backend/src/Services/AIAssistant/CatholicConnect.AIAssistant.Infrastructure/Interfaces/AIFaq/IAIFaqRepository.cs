namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIFaq
{
    /// <summary>
    /// Data access of the FAQ answer store: AIAssistant.usp_Faq_Manage (the AI FAQ staff page, and the record of an answer from the FAQ) and usp_Faq_Lookup (the chat's reads) through Dapper. The
    /// staff user of a change is the signed-in user (UserContextData), never a value of the request. An entry is never deleted: there is no delete method, and ActionId 3 of the procedure is reserved.
    /// </summary>
    public interface IAIFaqRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the FAQ entries and the total count (usp_Faq_Manage ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIFaqListResult>> GetAIFaqListAsync(AIFaqQueryDTO query);

        /// <summary>
        /// Returns one FAQ entry with its audit columns and its phrasings (usp_Faq_Manage ActionId 4, two result sets in one round trip).
        /// </summary>
        /// <param name="input">The entry identifier.</param>
        /// <returns>The entry, or null when it does not exist.</returns>
        Task<AIFaqResult?> GetAIFaqByIdAsync(AIFaqIdDTO input);

        /// <summary>
        /// Finds the Active entry that has a phrase with the key of the question (usp_Faq_Lookup ActionId 1: one index seek; the entry of the page wins over the entry of every page).
        /// </summary>
        /// <param name="input">The portal, page, language and key.</param>
        /// <returns>The entry, or null when there is none.</returns>
        Task<AIFaqAnswerResult?> FindAIFaqExactAsync(AIFaqLookupDTO input);

        /// <summary>
        /// Reads the Active phrases of the portal, page and language for the keyword-overlap match, at most the given number (usp_Faq_Lookup ActionId 2).
        /// </summary>
        /// <param name="input">The portal, page, language and the cap.</param>
        /// <returns>The candidate phrases.</returns>
        Task<List<AIFaqCandidateResult>> GetAIFaqCandidatesAsync(AIFaqLookupDTO input);

        /// <summary>
        /// Reads one Active entry of the portal and language by id (usp_Faq_Lookup ActionId 3).
        /// </summary>
        /// <param name="input">The portal, language and entry.</param>
        /// <returns>The entry, or null when it is not Active or is not of this portal and language.</returns>
        Task<AIFaqAnswerResult?> GetAIFaqAnswerByIdAsync(AIFaqLookupDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a FAQ entry as a Draft with its phrases (usp_Faq_Manage ActionId 1; CreatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The entry with its key and phrase set.</param>
        /// <returns>The new entry identifier, or a negative outcome code (AIFaqOutcome).</returns>
        Task<AIIdResult> AddAIFaqAsync(AIFaqSaveDTO input);

        /// <summary>
        /// Records one answer from the FAQ: the hit counters of the entry and the usage row, in one transaction (usp_Faq_Manage ActionId 7).
        /// </summary>
        /// <param name="input">The entry, the account, the user, the conversation, the latency and the estimated saved tokens.</param>
        /// <returns>The usage row, or -1 when the entry does not exist.</returns>
        Task<AIFaqHitResult> RecordAIFaqHitAsync(AIFaqHitDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a FAQ entry and replaces its phrases (usp_Faq_Manage ActionId 2; UpdatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The entry with its key and phrase set.</param>
        /// <returns>1, or a negative outcome code (AIFaqOutcome).</returns>
        Task<AIRowsAffectedResult> UpdateAIFaqAsync(AIFaqSaveDTO input);

        /// <summary>
        /// Sets the status of a FAQ entry (usp_Faq_Manage ActionId 6; UpdatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The entry and the new status.</param>
        /// <returns>1, 0 when it already had the status, or a negative outcome code (AIFaqOutcome).</returns>
        Task<AIRowsAffectedResult> UpdateAIFaqStatusAsync(AIFaqStatusDTO input);

        #endregion PUT Methods
    }
}
