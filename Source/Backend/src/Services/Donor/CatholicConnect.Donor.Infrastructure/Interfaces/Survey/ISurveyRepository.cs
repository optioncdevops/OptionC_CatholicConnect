namespace CatholicConnect.Donor.Infrastructure.Interfaces.Survey
{
    /// <summary>
    /// Data access of the survey builder (Donor.usp_Survey_Manage, script 029). The caller, his organisation and role come from UserContextData
    /// inside the implementation; the procedure checks every survey and question id against them.
    /// </summary>
    public interface ISurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's live event surveys.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey tab of Survey Details.
        /// Request Flow: SurveyService.GetListAsync() -> ISurveyRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Search = title prefix; sort title, event, created.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 5.
        /// Response Details: The page with the total.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<SurveyListResult>> GetListAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns the events an Admin may create a survey for.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Create Survey.
        /// Request Flow: SurveyService.GetEventPickerAsync() -> ISurveyRepository.GetEventPickerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Fund-raising, not deleted, Active or Completed, without a live survey.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 6.
        /// Response Details: The events.
        /// </remarks>
        /// <returns>The events.</returns>
        Task<List<SurveyEventResult>> GetEventPickerAsync();

        /// <summary>
        /// Returns one page of the organisation's events with answers to the default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey tab of Survey Details.
        /// Request Flow: SurveyService.GetDefaultSurveyEventsAsync() -> ISurveyRepository.GetDefaultSurveyEventsAsync() -> SQL Server.
        /// Validation Details: None; SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Search = event name prefix.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 8.
        /// Response Details: The page with the total.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<DefaultSurveyEventResult>> GetDefaultSurveyEventsAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns the default survey id (0 when none exists).
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey editor of the organisation's Admin (script 070).
        /// Request Flow: SurveyService.GetDefaultAsync() -> ISurveyRepository.GetDefaultAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The first live default survey.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 7.
        /// Response Details: The id row.
        /// </remarks>
        /// <returns>The id row.</returns>
        Task<DefaultSurveyResult> GetDefaultAsync();

        /// <summary>
        /// Returns a survey of the caller with its live questions and options, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The editor.
        /// Request Flow: SurveyService.GetByIdAsync() -> ISurveyRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None; SurveyKeyDTOValidator ran before the action.
        /// Business Logic: An Admin's event survey, or his organisation's default survey when no event is given.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 4.
        /// Response Details: The survey, or null.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>The survey, or null.</returns>
        Task<SurveyDetailResult?> GetByIdAsync(SurveyKeyDTO key);

        /// <summary>
        /// Returns the stored image name of a survey the caller may see, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: Survey/GetImage.
        /// Request Flow: SurveyService.GetImageAsync() -> ISurveyRepository.GetImageFileNameAsync() -> SQL Server.
        /// Validation Details: None; SurveyKeyDTOValidator ran before the action.
        /// Business Logic: The rule of each role is in the procedure.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 10.
        /// Response Details: The name, or null.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>The name, or null.</returns>
        Task<StoredFileResult?> GetImageFileNameAsync(SurveyKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Survey and the first save of the Default Survey.
        /// Request Flow: SurveyService.CreateAsync() -> ISurveyRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; SurveyCreateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 1.
        /// Response Details: The outcome and the new id.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> CreateAsync(SurveyCreateDTO input);

        /// <summary>
        /// Stores the server-generated image name of a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Survey/UploadImage after the file is saved.
        /// Request Flow: SurveyService.UploadImageAsync() -> ISurveyRepository.SetImageAsync() -> SQL Server.
        /// Validation Details: None; SurveyImageDTOValidator ran before the action.
        /// Business Logic: Answers the previous name for its file to be deleted.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 9.
        /// Response Details: The outcome and the previous name.
        /// </remarks>
        /// <param name="surveyId">The survey.</param>
        /// <param name="fileName">The stored name.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveyImageSetResult> SetImageAsync(int surveyId, string fileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the caller: the title and every question change in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor.
        /// Request Flow: SurveyService.UpdateAsync() -> ISurveyRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; SurveyUpdateDTOValidator ran before the action.
        /// Business Logic: Answered questions are versioned by the procedure.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 2.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>The outcome row.</returns>
        Task<OutcomeResult> UpdateAsync(SurveyUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a survey of the caller that has no answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on Survey Details.
        /// Request Flow: SurveyService.DeleteAsync() -> ISurveyRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None; SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Refused when answered.
        /// Repository Interaction: Donor.usp_Survey_Manage ActionId 3.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>The outcome row.</returns>
        Task<OutcomeResult> DeleteAsync(SurveyKeyDTO key);

        #endregion DELETE Methods
    }
}
