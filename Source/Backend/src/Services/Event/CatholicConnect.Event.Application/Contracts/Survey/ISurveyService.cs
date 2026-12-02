namespace CatholicConnect.Event.Application.Contracts.Survey
{
    /// <summary>
    /// Service contract of the Surveys page of the Event microservice (feature Surveys): the event and default surveys of the parish, their builder, cover image, results
    /// and the share with attendees of an event.
    /// Service Responsibility:
    /// - Declares the ResultArgs operations of the survey pages; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    public interface ISurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the surveys of a tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys page (Event Surveys and Default Surveys tabs).
        /// Request Flow: SurveyController.GetSurveys() -> ISurveyService.GetSurveyListAsync() -> ISurveyRepository.GetSurveyListAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the tab, filters, search, sort and paging as given.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyListAsync().
        /// Response Details: Success with a PagedResult of SurveyRowResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, filters, paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSurveyListAsync(SurveyQueryDTO query);

        /// <summary>
        /// Returns one survey for the builder, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms of the survey builder.
        /// Request Flow: SurveyController.GetSurveyById() -> ISurveyService.GetSurveyByIdAsync() -> ISurveyRepository.GetSurveyByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Id 0 answers the blank form with the events of the parish; a survey of another parish, a deleted one or a negative id answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyByIdAsync().
        /// Response Details: Success with a SurveyEditResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier, or 0.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetSurveyByIdAsync(int id);

        /// <summary>
        /// Returns the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover image on the survey cards and in the builder.
        /// Request Flow: SurveyController.GetSurveyImage() -> ISurveyService.GetSurveyImageAsync() -> ISurveyRepository and IFileHandlerService.
        /// Validation Details: The request must carry a user.
        /// Business Logic: The file name is read from the database, the bytes from the survey image folder under the service file root; a missing record or file answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyImageFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetSurveyImageAsync(int id);

        /// <summary>
        /// Returns the results of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page.
        /// Request Flow: SurveyController.GetSurveyResults() -> ISurveyService.GetSurveyResultsAsync() -> ISurveyRepository.GetSurveyResultsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The event filter applies to a default survey; a survey of another parish answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyResultsAsync().
        /// Response Details: Success with a SurveyReportResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event of a default survey, or null for every event.</param>
        /// <returns>ResultArgs containing the results.</returns>
        Task<ResultArgs> GetSurveyResultsAsync(int id, int? eventId);

        /// <summary>
        /// Returns one page of the text answers of a question.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers of the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyTextAnswers() -> ISurveyService.GetSurveyTextAnswersAsync() -> ISurveyRepository.GetSurveyTextAnswersAsync().
        /// Validation Details: SurveyTextAnswerQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Newest first, paged in SQL.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyTextAnswersAsync().
        /// Response Details: Success with a PagedResult of SurveyTextAnswerResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, question, event and paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSurveyTextAnswersAsync(SurveyTextAnswerQueryDTO query);

        /// <summary>
        /// Returns one page of the respondents of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The respondent list of the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyRespondents() -> ISurveyService.GetSurveyRespondentsAsync() -> ISurveyRepository.GetSurveyRespondentsAsync().
        /// Validation Details: SurveyRespondentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Sorted by submitted time or name, paged in SQL.
        /// Repository Interaction: Calls ISurveyRepository.GetSurveyRespondentsAsync().
        /// Response Details: Success with a PagedResult of SurveyRespondentResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSurveyRespondentsAsync(SurveyRespondentQueryDTO query);

        /// <summary>
        /// Returns one page of the attendees who were sent a survey and have not answered it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Not Answered" list of the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyPending() -> ISurveyService.GetSurveyPendingAsync() -> IEventSurveyRepository.GetSurveyPendingAsync().
        /// Validation Details: SurveyPendingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Sorted by invitation time, name or e-mail, paged in SQL.
        /// Repository Interaction: Calls IEventSurveyRepository.GetSurveyPendingAsync().
        /// Response Details: Success with a PagedResult of SurveyPendingResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The survey, event and paging.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSurveyPendingAsync(SurveyPendingQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the survey builder.
        /// Request Flow: SurveyController.SaveSurvey() -> ISurveyService.AddSurveyAsync() -> ISurveyRepository.AddSurveyAsync().
        /// Validation Details: SurveyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved successfully.", Conflict for a used title or the 200-survey limit,
        /// UnprocessableEntity for an event that is not of the parish or an invalid structure.
        /// Repository Interaction: Calls ISurveyRepository.AddSurveyAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSurveyAsync(SurveyDTO input);

        /// <summary>
        /// Uploads the cover image of a survey, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The image field of the survey builder.
        /// Request Flow: SurveyController.UploadSurveyImage() -> ISurveyService.UploadSurveyImageAsync() -> ISurveyRepository.SetSurveyImageAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: SurveyImageDTOValidator ran before the action (type, signature, size); the request must carry a user.
        /// Business Logic: The row is written first and the file saved second under a server-chosen name in the survey image folder; a failed save restores the previous image;
        /// the previous file is removed after a success.
        /// Repository Interaction: Calls ISurveyRepository.SetSurveyImageAsync().
        /// Response Details: Success with "Saved successfully."; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadSurveyImageAsync(int id, SurveyImageDTO input);

        /// <summary>
        /// Shares a survey with attendees of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Share dialog of the Surveys page.
        /// Request Flow: SurveyController.ShareSurvey() -> ISurveyService.ShareSurveyAsync() -> IEventSurveyRepository.ShareSurveyAsync().
        /// Validation Details: SurveyShareDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure records one invitation per attendee with an e-mail address with the status Not Sent (mail is off, decision EV8); the answer carries the number
        /// recorded and the status text. NotFound for a survey or event of another parish; Conflict for a survey that is not Published; UnprocessableEntity for an attendee
        /// that is not of the event or when no selected attendee has an e-mail address.
        /// Repository Interaction: Calls IEventSurveyRepository.ShareSurveyAsync().
        /// Response Details: Success with "Saved successfully." and a SurveyShareResult; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendees, subject and message.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ShareSurveyAsync(int id, int eventId, SurveyShareDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey with its questions and options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the survey builder.
        /// Request Flow: SurveyController.UpdateSurvey() -> ISurveyService.UpdateSurveyAsync() -> ISurveyRepository.UpdateSurveyAsync().
        /// Validation Details: SurveyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated successfully.", NotFound, Conflict for a used title or a survey that already has answers,
        /// UnprocessableEntity for an event that is not of the parish or an invalid structure.
        /// Repository Interaction: Calls ISurveyRepository.UpdateSurveyAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateSurveyAsync(int id, SurveyDTO input);

        /// <summary>
        /// Sets the status of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Draft, Published and Closed actions of the survey list.
        /// Request Flow: SurveyController.SetSurveyStatus() -> ISurveyService.SetSurveyStatusAsync() -> ISurveyRepository.SetSurveyStatusAsync().
        /// Validation Details: SurveyStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "Updated successfully."; a survey of another parish or a deleted one answers NotFound.
        /// Repository Interaction: Calls ISurveyRepository.SetSurveyStatusAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The survey and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetSurveyStatusAsync(SurveyStatusDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a survey.
        /// Request Flow: SurveyController.DeleteSurvey() -> ISurveyService.DeleteSurveyAsync() -> ISurveyRepository.DeleteSurveyAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; the responses and the image file stay (decision P9-5).
        /// Repository Interaction: Calls ISurveyRepository.DeleteSurveyAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSurveyAsync(int id);

        /// <summary>
        /// Deletes one question, with its options, of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of one question in the survey builder.
        /// Request Flow: SurveyController.DeleteSurveyQuestion() -> ISurveyService.DeleteSurveyQuestionAsync() -> IEventSurveyRepository.DeleteSurveyQuestionAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; a survey that already has answers is locked (409) and a survey with one question keeps it (422).
        /// Repository Interaction: Calls IEventSurveyRepository.DeleteSurveyQuestionAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSurveyQuestionAsync(int id, int questionId);

        /// <summary>
        /// Removes the cover image of a survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Remove" link of the image field.
        /// Request Flow: SurveyController.DeleteSurveyImage() -> ISurveyService.DeleteSurveyImageAsync() -> ISurveyRepository.SetSurveyImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The row is cleared first and the previous file removed second (a failed removal is logged, not shown); a survey without an image answers
        /// "Deleted successfully." as well.
        /// Repository Interaction: Calls ISurveyRepository.SetSurveyImageAsync() with no file name.
        /// Response Details: Success with "Deleted successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSurveyImageAsync(int id);

        #endregion DELETE Methods
    }
}
