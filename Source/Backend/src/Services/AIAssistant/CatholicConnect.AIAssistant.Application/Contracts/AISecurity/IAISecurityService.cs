namespace CatholicConnect.AIAssistant.Application.Contracts.AISecurity
{
    /// <summary>
    /// Service contract of the AI Security page of the Acutis portal: the chat requests the rules blocked (who, which organization, when, the category and an excerpt), with a summary and a review. Acts as
    /// the business-logic layer between AISecurityController and IAISecurityRepository. A security event is never deleted by staff, so this contract has no delete method. The staff user of a review is
    /// the signed-in user, never a value of the request.
    /// </summary>
    public interface IAISecurityService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the blocked requests, the newest first.
        /// </summary>
        /// <param name="query">The date range, the filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AISecurityEventListResult.</returns>
        Task<ResultArgs> GetAISecurityEventListAsync(AISecurityEventQueryDTO query);

        /// <summary>
        /// Returns the totals, the categories and the top users of a date range.
        /// </summary>
        /// <param name="query">The date range and the portal.</param>
        /// <returns>ResultArgs containing the AISecuritySummaryResult.</returns>
        Task<ResultArgs> GetAISecuritySummaryAsync(AISecuritySummaryQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a blocked request reviewed, or reopens it.
        /// </summary>
        /// <param name="input">The event, the new state and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReviewAISecurityEventAsync(AISecurityReviewDTO input);

        #endregion PUT Methods
    }
}
