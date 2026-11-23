namespace CatholicConnect.Donor.Application.Contracts.SurveyAnswer
{
    /// <summary>
    /// Business logic of answering a survey: the post-donation survey, the save, the donor's answered surveys and his read-only answers
    /// (PHASE.md 1.1 "Answering (G5)", "Donor Survey page"; item D-B.16).
    /// </summary>
    public interface ISurveyAnswerService
    {
        #region GET Methods

        /// <summary>
        /// Returns the survey offered to the caller for an event, or no data when nothing is offered.
        /// </summary>
        /// <remarks>
        /// Purpose: The post-donation survey dialog.
        /// Request Flow: SurveyAnswerController.GetForEvent() -> ISurveyAnswerService.GetForEventAsync() -> ISurveyAnswerRepository.GetForEventAsync().
        /// Validation Details: SurveyEventDTOValidator ran before the action.
        /// Business Logic: An event the caller may not see is NotFound.
        /// Repository Interaction: Calls ISurveyAnswerRepository.GetForEventAsync().
        /// Response Details: Success with the survey or null; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the survey.</returns>
        Task<ResultArgs> GetForEventAsync(SurveyEventDTO key);

        /// <summary>
        /// Returns one page of the surveys the caller answered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor's Survey page.
        /// Request Flow: SurveyAnswerController.GetMine() -> ISurveyAnswerService.GetMineAsync() -> ISurveyAnswerRepository.GetMineAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls ISurveyAnswerRepository.GetMineAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetMineAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns the caller's answers of one survey and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only view.
        /// Request Flow: SurveyAnswerController.GetMyAnswers() -> ISurveyAnswerService.GetMyAnswersAsync() -> ISurveyAnswerRepository.GetMyAnswersAsync().
        /// Validation Details: SurveyAnswerKeyDTOValidator ran before the action.
        /// Business Logic: No answer is NotFound.
        /// Repository Interaction: Calls ISurveyAnswerRepository.GetMyAnswersAsync().
        /// Response Details: Success with the survey; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="key">The survey and the event.</param>
        /// <returns>ResultArgs with the survey.</returns>
        Task<ResultArgs> GetMyAnswersAsync(SurveyAnswerKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit of the survey dialog and of the survey page.
        /// Request Flow: SurveyAnswerController.Save() -> ISurveyAnswerService.SaveAsync() -> ISurveyAnswerRepository.SaveAsync().
        /// Validation Details: SurveyAnswerSaveDTOValidator ran before the action.
        /// Business Logic: One response per donor, survey and event.
        /// Repository Interaction: Calls ISurveyAnswerRepository.SaveAsync().
        /// Response Details: Created; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The survey, the event and the answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveAsync(SurveyAnswerSaveDTO input);

        #endregion POST Methods
    }
}
