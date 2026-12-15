namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AISecurity
{
    /// <summary>
    /// Data access of the AI Security page: AIAssistant.usp_SecurityEvent_Manage through Dapper (ActionIds 2, 3 and 4). The reviewing staff user is the signed-in user (UserContextData), never a value of
    /// the request. A security event is never deleted by staff: there is no delete method (the retention job removes old rows).
    /// </summary>
    public interface IAISecurityRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the blocked requests and the total count (usp_SecurityEvent_Manage ActionId 2, one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AISecurityEventListResult>> GetAISecurityEventListAsync(AISecurityEventQueryDTO query);

        /// <summary>
        /// Returns the totals, the categories and the top users of the range (usp_SecurityEvent_Manage ActionId 3, one round trip).
        /// </summary>
        /// <param name="query">The date range and the portal.</param>
        /// <returns>The summary.</returns>
        Task<AISecuritySummaryResult> GetAISecuritySummaryAsync(AISecuritySummaryQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a blocked request reviewed, or reopens it (usp_SecurityEvent_Manage ActionId 4).
        /// </summary>
        /// <param name="input">The event, the new state and the note.</param>
        /// <returns>RowsAffected 1 when changed, 0 when it already was in that state with the same note, -1 when the event does not exist.</returns>
        Task<AIRowsAffectedResult> ReviewAISecurityEventAsync(AISecurityReviewDTO input);

        #endregion PUT Methods
    }
}
