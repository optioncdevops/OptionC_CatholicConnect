namespace CatholicConnect.Parish.Application.Contracts.SurveyResponse
{
    /// <summary>
    /// Business logic of the Survey Form of the Parish microservice (menu "Survey Form", feature 90): the open surveys, the form of one, the caller's answers
    /// (once per survey); every method returns a ResultArgs with an explicit status and a catalog message.
    /// </summary>
    public interface ISurveyResponseService
    {
        /// <summary>Returns one page of the open surveys of the parish with the caller's answered flag.</summary>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetOpenSurveysAsync(OpenSurveyQueryDTO query);

        /// <summary>Returns the form of one open survey.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetFormAsync(int surveyId);

        /// <summary>Saves the caller's answers to one open survey.</summary>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>ResultArgs with the outcome and the new response identifier.</returns>
        Task<ResultArgs> SaveAsync(SurveyResponseDTO input);
    }
}
