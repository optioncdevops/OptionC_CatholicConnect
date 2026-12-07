namespace CatholicConnect.Donor.Application.Contracts.Survey
{
    /// <summary>
    /// Business logic of the survey builder (Survey Details, Create / Edit Survey, the Default Survey, the survey image), PHASE.md 1.1, items
    /// D-B.13, D-B.14, D-B.15.
    /// </summary>
    public interface ISurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Admin organisation's live event surveys.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey tab of Survey Details.
        /// Request Flow: SurveyController.GetList() -> ISurveyService.GetListAsync() -> ISurveyRepository.GetListAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls ISurveyRepository.GetListAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns the events the Admin may create a survey for.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Create Survey.
        /// Request Flow: SurveyController.GetEventPicker() -> ISurveyService.GetEventPickerAsync() -> ISurveyRepository.GetEventPickerAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls ISurveyRepository.GetEventPickerAsync().
        /// Response Details: Success with the events; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        Task<ResultArgs> GetEventPickerAsync();

        /// <summary>
        /// Returns one page of the Admin organisation's events with answers to the default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey tab.
        /// Request Flow: SurveyController.GetDefaultSurveyEvents() -> ISurveyService.GetDefaultSurveyEventsAsync() -> ISurveyRepository.GetDefaultSurveyEventsAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls ISurveyRepository.GetDefaultSurveyEventsAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetDefaultSurveyEventsAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns the id of the default survey (0 when none exists).
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey editor of the organisation's Admin (script 070).
        /// Request Flow: SurveyController.GetDefault() -> ISurveyService.GetDefaultAsync() -> ISurveyRepository.GetDefaultAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls ISurveyRepository.GetDefaultAsync().
        /// Response Details: Success with the id; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the id.</returns>
        Task<ResultArgs> GetDefaultAsync();

        /// <summary>
        /// Returns a survey of the caller for the editor.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor.
        /// Request Flow: SurveyController.GetById() -> ISurveyService.GetByIdAsync() -> ISurveyRepository.GetByIdAsync().
        /// Validation Details: SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Out of scope is NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetByIdAsync().
        /// Response Details: Success with the survey; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>ResultArgs with the survey.</returns>
        Task<ResultArgs> GetByIdAsync(SurveyKeyDTO key);

        /// <summary>
        /// Returns the image of a survey the caller may see as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The survey cards and pages.
        /// Request Flow: SurveyController.GetImage() -> ISurveyService.GetImageAsync() -> ISurveyRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: SurveyKeyDTOValidator ran before the action.
        /// Business Logic: No image, a missing file or out of scope is NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetImageFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetImageAsync(SurveyKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an Admin's event survey, or his organisation's default survey when no event is given.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Survey; the first save of the Default Survey.
        /// Request Flow: SurveyController.Create() -> ISurveyService.CreateAsync() -> ISurveyRepository.CreateAsync().
        /// Validation Details: SurveyCreateDTOValidator ran before the action.
        /// Business Logic: An Admin must name an event; the title, the event and the default survey are checked by the procedure.
        /// Repository Interaction: Calls ISurveyRepository.CreateAsync().
        /// Response Details: Created with the id; BadRequest; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(SurveyCreateDTO input);

        /// <summary>
        /// Stores the image of a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The image of the editor.
        /// Request Flow: SurveyController.UploadImage() -> ISurveyService.UploadImageAsync() -> IFileHandlerService and ISurveyRepository.SetImageAsync().
        /// Validation Details: SurveyImageDTOValidator ran before the action.
        /// Business Logic: A server-generated name; the previous file is deleted.
        /// Repository Interaction: Calls ISurveyRepository.SetImageAsync().
        /// Response Details: Success; BadRequest; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The survey and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadImageAsync(SurveyImageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor.
        /// Request Flow: SurveyController.Update() -> ISurveyService.UpdateAsync() -> ISurveyRepository.UpdateAsync().
        /// Validation Details: SurveyUpdateDTOValidator ran before the action.
        /// Business Logic: Answered questions are versioned by the procedure.
        /// Repository Interaction: Calls ISurveyRepository.UpdateAsync().
        /// Response Details: Success; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(SurveyUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) an Admin's survey that has no answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on Survey Details.
        /// Request Flow: SurveyController.Delete() -> ISurveyService.DeleteAsync() -> ISurveyRepository.DeleteAsync().
        /// Validation Details: SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Refused when answered.
        /// Repository Interaction: Calls ISurveyRepository.DeleteAsync().
        /// Response Details: Success; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(SurveyKeyDTO key);

        #endregion DELETE Methods
    }
}
