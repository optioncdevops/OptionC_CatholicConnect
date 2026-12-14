namespace CatholicConnect.AIAssistant.Application.Contracts.AIFaq
{
    /// <summary>
    /// Service contract of the FAQ entries of the AI FAQ page of the Acutis portal. Acts as the business-logic layer between AIFaqController and IAIFaqRepository. An entry is never deleted (it is
    /// retired), so this contract has no delete method. Every answer is screened with the safety rules of the chat before it is saved or activated. The staff user of every change is the signed-in
    /// user, never a value of the request.
    /// </summary>
    public interface IAIFaqService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the FAQ entries.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIFaqListResult.</returns>
        Task<ResultArgs> GetAIFaqListAsync(AIFaqQueryDTO query);

        /// <summary>
        /// Returns one FAQ entry with its answer, its audit columns and its phrasings.
        /// </summary>
        /// <param name="input">The entry identifier.</param>
        /// <returns>ResultArgs containing the AIFaqResult, or NotFound.</returns>
        Task<ResultArgs> GetAIFaqByIdAsync(AIFaqIdDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a FAQ entry as a Draft with its phrasings.
        /// </summary>
        /// <param name="input">The entry.</param>
        /// <returns>ResultArgs with the new entry identifier.</returns>
        Task<ResultArgs> AddAIFaqAsync(AIFaqDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a FAQ entry and replaces its phrasings.
        /// </summary>
        /// <param name="input">The entry identifier and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAIFaqAsync(AIFaqUpdateDTO input);

        /// <summary>
        /// Changes the status of a FAQ entry; activating screens the answer.
        /// </summary>
        /// <param name="input">The entry identifier and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAIFaqStatusAsync(AIFaqStatusDTO input);

        #endregion PUT Methods
    }
}
