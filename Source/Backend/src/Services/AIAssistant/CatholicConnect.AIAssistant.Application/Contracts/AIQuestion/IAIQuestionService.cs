namespace CatholicConnect.AIAssistant.Application.Contracts.AIQuestion
{
    /// <summary>
    /// Service contract of the top questions list of the AI FAQ page of the Acutis portal. Acts as the business-logic layer between AIQuestionController and IAIQuestionRepository. A statistic row is
    /// never deleted (it is dismissed), so this contract has no delete method. The staff user of every change is the signed-in user, never a value of the request.
    /// </summary>
    public interface IAIQuestionService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the asked questions, the most asked first.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIQuestionListResult.</returns>
        Task<ResultArgs> GetAIQuestionListAsync(AIQuestionQueryDTO query);

        /// <summary>
        /// Returns one asked question with its sample answer.
        /// </summary>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>ResultArgs containing the AIQuestionResult, or NotFound.</returns>
        Task<ResultArgs> GetAIQuestionByIdAsync(AIQuestionIdDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Makes a Draft FAQ entry from an asked question.
        /// </summary>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>ResultArgs with the new FAQ entry identifier.</returns>
        Task<ResultArgs> PromoteAIQuestionAsync(AIQuestionIdDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Hides an asked question from the top list, or shows it again.
        /// </summary>
        /// <param name="input">The statistic identifier and the new state.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DismissAIQuestionAsync(AIQuestionDismissDTO input);

        #endregion PUT Methods
    }
}
