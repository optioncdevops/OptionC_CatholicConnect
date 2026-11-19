namespace CatholicConnect.Event.Infrastructure.Interfaces.EventSurvey
{
    /// <summary>
    /// Repository interface of the Event side of the surveys (Event.usp_EventSurvey_Manage): the share with attendees and the participant actions, which check the
    /// participant's Confirmed booking before they run the survey engine.
    /// Repository Responsibility:
    /// - Declares the procedure calls used by SurveyService (share) and ParticipantSurveyService; the parish and the staff user, or the participant, are UserContextData's.
    /// </summary>
    public interface IEventSurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the surveys a participant may answer for a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys list of a booking in the participant portal.
        /// Request Flow: IParticipantSurveyService.GetMySurveyListAsync() -> IEventSurveyRepository.GetMySurveyListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The participant is the one of the participant token; a booking of another participant, or one that is not Confirmed, gives no header row.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Two (participant surveys) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A MySurveyListResult, or null.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The surveys, or null.</returns>
        Task<MySurveyListResult?> GetMySurveyListAsync(int bookingId);

        /// <summary>
        /// Reads one survey form of a Confirmed booking with the participant's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey (read only once answered).
        /// Request Flow: IParticipantSurveyService.GetMySurveyAsync() -> IEventSurveyRepository.GetMySurveyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The booking is checked here, then the engine returns the form; a survey that is not Published and not yet answered gives no form.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Three (participant form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyFormResult, or null.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The form, or null.</returns>
        Task<SurveyFormResult?> GetMySurveyAsync(int bookingId, int surveyId);

        /// <summary>
        /// Reads the file name of the cover image of a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The download of the survey image in the participant portal.
        /// Request Flow: IParticipantSurveyService.GetMySurveyImageAsync() -> IEventSurveyRepository.GetMySurveyImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A booking of another participant or one that is not Confirmed, a survey not of the event or without an image gives no file name.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Five (participant image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the file name, or 0.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> GetMySurveyImageFileNameAsync(int bookingId, int surveyId);

        /// <summary>
        /// Reads one page of the attendees who were sent a survey and have not answered it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Not Answered" list of the Survey Results page.
        /// Request Flow: ISurveyService.GetSurveyPendingAsync() -> IEventSurveyRepository.GetSurveyPendingAsync() -> SQL Server.
        /// Validation Details: None; the query was validated.
        /// Business Logic: The parish is the signed-in user's; the procedure lists the invited attendees whose participant has no response, filtered and sorted in SQL.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Six (pending) through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of SurveyPendingResult.
        /// </remarks>
        /// <param name="query">The survey, the optional event and the paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SurveyPendingResult>> GetSurveyPendingAsync(SurveyPendingQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the share of a survey with attendees of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Share dialog of the Surveys page.
        /// Request Flow: ISurveyService.ShareSurveyAsync() -> IEventSurveyRepository.ShareSurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The attendee ids go as one JSON array; the procedure keeps only attendees of the event, resolves their e-mail addresses (attendees without one are skipped)
        /// and records one invitation per attendee with the status Not Sent; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.One (share) through IDapperHandler.QuerySingleAsync (the first result set).
        /// Response Details: The outcome row: the number recorded, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendees, subject and message.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> ShareSurveyAsync(int id, int eventId, SurveyShareDTO input);

        /// <summary>
        /// Saves a participant's answers to a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey.
        /// Request Flow: IParticipantSurveyService.SaveMySurveyAsync() -> IEventSurveyRepository.SaveMySurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The answers go as one JSON array; the booking is checked here, then the engine stores the response once per survey and event.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Four (participant answers) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the response id, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The answers.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveyResponseSaveResult> SaveMySurveyAsync(int bookingId, int surveyId, SurveyAnswersDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question, with its options, of a survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of one question in the survey builder.
        /// Request Flow: ISurveyService.DeleteSurveyQuestionAsync() -> IEventSurveyRepository.DeleteSurveyQuestionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a survey that has responses and a survey that would be left without a question; the remaining questions are renumbered.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Seven (delete question) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 done, 0 not found, -28 the survey has responses, -2 the last question.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveySaveResult> DeleteSurveyQuestionAsync(int id, int questionId);

        #endregion DELETE Methods
    }
}
