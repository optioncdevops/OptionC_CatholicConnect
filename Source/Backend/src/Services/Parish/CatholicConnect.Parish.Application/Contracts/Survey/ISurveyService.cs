namespace CatholicConnect.Parish.Application.Contracts.Survey
{
    /// <summary>
    /// Business logic of the surveys of the Parish microservice and their questions (menu "Survey", feature 87); every method returns a ResultArgs with an
    /// explicit status and a catalog message.
    /// </summary>
    public interface ISurveyService
    {
        /// <summary>Returns one page of the surveys of the parish.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSurveysAsync(SurveyQueryDTO query);

        /// <summary>Returns one survey of the parish.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs containing the survey.</returns>
        Task<ResultArgs> GetSurveyAsync(int id);

        /// <summary>Adds a survey to the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddSurveyAsync(SurveyDTO input);

        /// <summary>Updates a survey of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSurveyAsync(SurveyUpdateDTO input);

        /// <summary>Deletes a survey of the parish with its questions.</summary>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSurveyAsync(int id);

        /// <summary>Returns the questions of one survey of the parish.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the questions.</returns>
        Task<ResultArgs> GetQuestionsAsync(int surveyId);

        /// <summary>Returns one question of a survey of the parish with its options.</summary>
        /// <param name="id">The question identifier.</param>
        /// <returns>ResultArgs containing the question.</returns>
        Task<ResultArgs> GetQuestionAsync(int id);

        /// <summary>Adds a question to a survey of the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddQuestionAsync(SurveyQuestionDTO input);

        /// <summary>Updates a question of a survey of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateQuestionAsync(SurveyQuestionUpdateDTO input);

        /// <summary>Deletes a question of a survey of the parish.</summary>
        /// <param name="id">The question identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteQuestionAsync(int id);

        /// <summary>Returns the results of one survey of the parish.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the results.</returns>
        Task<ResultArgs> GetResultsAsync(int surveyId);

        /// <summary>Returns one page of the text answers of one question of a survey of the parish.</summary>
        /// <param name="query">The question and the paging values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetTextAnswersAsync(SurveyTextAnswerQueryDTO query);
    }
}
