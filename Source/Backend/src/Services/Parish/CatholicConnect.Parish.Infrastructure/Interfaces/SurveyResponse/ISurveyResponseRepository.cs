namespace CatholicConnect.Parish.Infrastructure.Interfaces.SurveyResponse
{
    /// <summary>
    /// Data access of the Survey Form of the Parish microservice (Parish.usp_SurveyResponse_Manage ActionIds 1 to 3); the parish and the user are the token's.
    /// </summary>
    public interface ISurveyResponseRepository
    {
        /// <summary>Reads one page of the open surveys of the parish with the caller's answered flag.</summary>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<OpenSurveyResult>> GetOpenAsync(OpenSurveyQueryDTO query);

        /// <summary>Reads the form of one open survey: the survey with the caller's state, its questions and their options.</summary>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The form, or null when the survey is not open.</returns>
        Task<SurveyFormResult?> GetFormAsync(int surveyId);

        /// <summary>Saves the caller's answers to one open survey.</summary>
        /// <param name="input">The survey and the answers.</param>
        /// <returns>The outcome: the new response identifier or a SurveyResponseSaveStatus.</returns>
        Task<SurveySaveResult> SaveAsync(SurveyResponseDTO input);
    }
}
