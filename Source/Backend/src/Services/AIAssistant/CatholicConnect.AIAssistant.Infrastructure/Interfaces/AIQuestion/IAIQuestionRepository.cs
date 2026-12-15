namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIQuestion
{
    /// <summary>
    /// Data access of the question statistics: AIAssistant.usp_QuestionStat_Manage through Dapper (the AI Questions staff page, and the record of an asked question by the chat). The staff user of
    /// a change is the signed-in user (UserContextData), never a value of the request. A row is never deleted: there is no delete method, and ActionId 3 of the procedure is reserved.
    /// </summary>
    public interface IAIQuestionRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the asked questions and the total count (usp_QuestionStat_Manage ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIQuestionListResult>> GetAIQuestionListAsync(AIQuestionQueryDTO query);

        /// <summary>
        /// Returns one asked question with its sample answer (usp_QuestionStat_Manage ActionId 4).
        /// </summary>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>The question, or null when it does not exist.</returns>
        Task<AIQuestionResult?> GetAIQuestionByIdAsync(AIQuestionIdDTO input);

        /// <summary>
        /// Returns the questions the automatic FAQ job may turn into a FAQ entry, most asked first (QueryText.AIQuestionAutoLearnCandidates: filtered by the minimum asks and the missing entry in SQL, a bounded batch).
        /// </summary>
        /// <param name="query">The fewest asks and the most rows.</param>
        /// <returns>The candidates with their samples; empty when there is none.</returns>
        Task<List<AIQuestionResult>> GetAIQuestionAutoLearnCandidatesAsync(AIQuestionAutoLearnQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records one asked question: the counters of its row and, when allowed, the samples (usp_QuestionStat_Manage ActionId 1). It holds no user, account or organization.
        /// </summary>
        /// <param name="input">The portal, page, language, key, samples and who answered.</param>
        /// <returns>The statistic row, or -1 when the key was not valid.</returns>
        Task<AIQuestionRecordResult> RecordAIQuestionAsync(AIQuestionRecordDTO input);

        /// <summary>
        /// Records the rating of one answer (usp_QuestionStat_Manage ActionId 7): moves the thumbs counters of the question statistic and of the FAQ entry the answer came from, and flags that entry
        /// for review on a thumbs down. The statistic row is never created here, and the call holds no user, account or organization.
        /// </summary>
        /// <param name="input">The question key, the FAQ entry and the previous and new rating.</param>
        /// <returns>How many statistic rows and FAQ entries were changed, and whether the entry was flagged.</returns>
        Task<AIQuestionFeedbackResult> RecordAIQuestionFeedbackAsync(AIQuestionFeedbackDTO input);

        /// <summary>
        /// Makes a Draft FAQ entry from an asked question and links it (usp_QuestionStat_Manage ActionId 6; CreatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>The new FAQ entry identifier, or a negative outcome code (AIQuestionOutcome).</returns>
        Task<AIIdResult> PromoteAIQuestionAsync(AIQuestionIdDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Hides an asked question from the top list or shows it again (usp_QuestionStat_Manage ActionId 2; the staff user is the signed-in user). Nothing is deleted.
        /// </summary>
        /// <param name="input">The statistic identifier and the new state.</param>
        /// <returns>1, 0 when nothing changed, or -1 when the row does not exist.</returns>
        Task<AIRowsAffectedResult> DismissAIQuestionAsync(AIQuestionDismissDTO input);

        #endregion PUT Methods
    }
}
