namespace CatholicConnect.Donor.Infrastructure.Interfaces.SurveyAnswer
{
    /// <summary>
    /// Data access of a donor's survey answers (Donor.usp_SurveyAnswer_Manage, script 030). The donor comes from UserContextData inside the
    /// implementation.
    /// </summary>
    public interface ISurveyAnswerRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the survey offered to the caller for an event, or null when he may not see the event.
        /// </summary>
        /// <remarks>
        /// Purpose: The post-donation survey dialog.
        /// Request Flow: SurveyAnswerService.GetForEventAsync() -> ISurveyAnswerRepository.GetForEventAsync() -> SQL Server.
        /// Validation Details: None; SurveyEventDTOValidator ran before the action.
        /// Business Logic: The event's switch, the organisation's setting, not answered yet.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 1.
        /// Response Details: The offer (the survey may be null), or null.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>The offer, or null.</returns>
        Task<SurveyOfferResult?> GetForEventAsync(SurveyEventDTO key);

        /// <summary>
        /// Returns one page of the surveys the caller answered.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor's Survey page.
        /// Request Flow: SurveyAnswerService.GetMineAsync() -> ISurveyAnswerRepository.GetMineAsync() -> SQL Server.
        /// Validation Details: None; SurveyQueryDTOValidator ran before the action.
        /// Business Logic: One row per survey and event.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 3.
        /// Response Details: The page with the total.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<SurveyHeaderResult>> GetMineAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns the caller's answers of one survey and event, or null when he has none.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only view of the donor's Survey page.
        /// Request Flow: SurveyAnswerService.GetMyAnswersAsync() -> ISurveyAnswerRepository.GetMyAnswersAsync() -> SQL Server.
        /// Validation Details: None; SurveyAnswerKeyDTOValidator ran before the action.
        /// Business Logic: Removed questions he answered are included.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 4.
        /// Response Details: The survey with the answers, or null.
        /// </remarks>
        /// <param name="key">The survey and the event.</param>
        /// <returns>The survey, or null.</returns>
        Task<SurveyToAnswerResult?> GetMyAnswersAsync(SurveyAnswerKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the caller's answers.
        /// </summary>
        /// <remarks>
        /// Purpose: Submit of the survey dialog and of the survey page.
        /// Request Flow: SurveyAnswerService.SaveAsync() -> ISurveyAnswerRepository.SaveAsync() -> SQL Server.
        /// Validation Details: None; SurveyAnswerSaveDTOValidator ran before the action.
        /// Business Logic: One transaction; the procedure checks the survey, the questions, the options and earlier answers.
        /// Repository Interaction: Donor.usp_SurveyAnswer_Manage ActionId 2.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The survey, the event and the answers.</param>
        /// <returns>The outcome row.</returns>
        Task<OutcomeResult> SaveAsync(SurveyAnswerSaveDTO input);

        #endregion POST Methods
    }
}
