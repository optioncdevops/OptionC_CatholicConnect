namespace CatholicConnect.AIAssistant.Application.Contracts.AIFeedback
{
    /// <summary>
    /// Service contract of the AI Feedback report of the Acutis portal: the thumbs the chat answers received, with the questions they touched. Acts as the business-logic layer between
    /// AIFeedbackController and IAIFeedbackRepository. No method returns the question or the answer of a chat.
    /// </summary>
    public interface IAIFeedbackService
    {
        #region GET Methods

        /// <summary>
        /// Returns the summary of the ratings of a date range.
        /// </summary>
        /// <param name="query">The date range and the filters.</param>
        /// <returns>ResultArgs containing the AIFeedbackSummaryResult.</returns>
        Task<ResultArgs> GetAIFeedbackSummaryAsync(AIFeedbackSummaryQueryDTO query);

        /// <summary>
        /// Returns one page of the ratings.
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIFeedbackListResult.</returns>
        Task<ResultArgs> GetAIFeedbackListAsync(AIFeedbackListQueryDTO query);

        /// <summary>
        /// Returns one page of the questions the thumbs touched.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIFeedbackQuestionResult.</returns>
        Task<ResultArgs> GetAIFeedbackQuestionListAsync(AIFeedbackQuestionListQueryDTO query);

        #endregion GET Methods
    }
}
