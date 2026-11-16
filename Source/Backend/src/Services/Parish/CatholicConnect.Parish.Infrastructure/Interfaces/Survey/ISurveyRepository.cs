namespace CatholicConnect.Parish.Infrastructure.Interfaces.Survey
{
    /// <summary>
    /// Data access of the surveys of the Parish microservice and their questions (Parish.usp_Survey_Manage, Parish.usp_SurveyQuestion_Manage); the parish and
    /// the user are the token's.
    /// </summary>
    public interface ISurveyRepository
    {
        /// <summary>Reads one page of the surveys of the parish.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SurveyListResult>> GetListAsync(SurveyQueryDTO query);

        /// <summary>Reads one survey of the parish.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The survey, or null.</returns>
        Task<SurveyResult?> GetByIdAsync(int id);

        /// <summary>Adds a survey to the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<SurveySaveResult> AddAsync(SurveyDTO input);

        /// <summary>Updates a survey of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<SurveySaveResult> UpdateAsync(SurveyUpdateDTO input);

        /// <summary>Deletes (soft delete) a survey of the parish with its questions.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>The outcome.</returns>
        Task<SurveySaveResult> DeleteAsync(int id);

        /// <summary>Reads the live questions of one survey of the parish.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The questions by order.</returns>
        Task<List<SurveyQuestionListResult>> GetQuestionsAsync(int surveyId);

        /// <summary>Reads one question of a survey of the parish with its options.</summary>
        /// <param name="id">The question identifier.</param>
        /// <returns>The question, or null.</returns>
        Task<SurveyQuestionResult?> GetQuestionByIdAsync(int id);

        /// <summary>Adds a question to a survey of the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<SurveySaveResult> AddQuestionAsync(SurveyQuestionDTO input);

        /// <summary>Updates a question of a survey of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<SurveySaveResult> UpdateQuestionAsync(SurveyQuestionUpdateDTO input);

        /// <summary>Deletes (soft delete) a question of a survey of the parish.</summary>
        /// <param name="id">The question identifier.</param>
        /// <returns>The outcome.</returns>
        Task<SurveySaveResult> DeleteQuestionAsync(int id);

        /// <summary>Reads the results of one survey of the parish: the response count, the answer count of each question and the count of each option.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The results, or null when the survey is not a live one of the parish.</returns>
        Task<SurveyResultsResult?> GetResultsAsync(int surveyId);

        /// <summary>Reads one page of the text answers of one question of a survey of the parish, the latest first.</summary>
        /// <param name="query">The question and the paging values.</param>
        /// <returns>The page and the total count (none for a question of another parish).</returns>
        Task<PagedResult<SurveyTextAnswerResult>> GetTextAnswersAsync(SurveyTextAnswerQueryDTO query);
    }
}
