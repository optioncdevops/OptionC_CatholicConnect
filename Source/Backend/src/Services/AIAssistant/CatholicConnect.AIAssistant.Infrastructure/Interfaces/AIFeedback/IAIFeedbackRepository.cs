namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIFeedback
{
    /// <summary>
    /// Data access of the AI Feedback report of the Acutis portal: AIAssistant.usp_Feedback_Manage through Dapper. No method returns the question or the answer of a chat.
    /// </summary>
    public interface IAIFeedbackRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the summary of the ratings of a date range (ActionId 1: the totals and the thumbs of each portal in one round trip).
        /// </summary>
        /// <param name="query">The date range and the filters.</param>
        /// <returns>The summary.</returns>
        Task<AIFeedbackSummaryResult> GetAIFeedbackSummaryAsync(AIFeedbackSummaryQueryDTO query);

        /// <summary>
        /// Returns one page of the ratings and the total count (ActionId 2, one round trip).
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIFeedbackListResult>> GetAIFeedbackListAsync(AIFeedbackListQueryDTO query);

        /// <summary>
        /// Returns one page of the questions the thumbs touched and the total count (ActionId 3, one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIFeedbackQuestionResult>> GetAIFeedbackQuestionListAsync(AIFeedbackQuestionListQueryDTO query);

        #endregion GET Methods
    }
}
