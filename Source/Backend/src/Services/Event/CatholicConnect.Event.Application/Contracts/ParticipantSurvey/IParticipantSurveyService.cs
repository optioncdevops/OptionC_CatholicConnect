namespace CatholicConnect.Event.Application.Contracts.ParticipantSurvey
{
    /// <summary>
    /// Service contract of the participant surveys of the Event microservice: the surveys a participant with a Confirmed booking answers in the participant portal, once
    /// per survey and event (decision P9-7).
    /// Service Responsibility:
    /// - Declares the ResultArgs operations of the participant surveys; the participant is the one of the participant token, never a value of the request.
    /// </summary>
    public interface IParticipantSurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys a participant may answer for a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys list of a booking in My Events.
        /// Request Flow: ParticipantSurveyController.GetMySurveys() -> IParticipantSurveyService.GetMySurveyListAsync() -> IEventSurveyRepository.GetMySurveyListAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant, or one that is not Confirmed, answers NotFound.
        /// Repository Interaction: Calls IEventSurveyRepository.GetMySurveyListAsync().
        /// Response Details: Success with a MySurveyListResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>ResultArgs containing the surveys.</returns>
        Task<ResultArgs> GetMySurveyListAsync(int bookingId);

        /// <summary>
        /// Returns one survey of a Confirmed booking with the participant's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey (read only once answered).
        /// Request Flow: ParticipantSurveyController.GetMySurvey() -> IParticipantSurveyService.GetMySurveyAsync() -> IEventSurveyRepository.GetMySurveyAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant or one that is not Confirmed, a survey not of the event, or one that is not Published and not yet answered, answers NotFound.
        /// Repository Interaction: Calls IEventSurveyRepository.GetMySurveyAsync().
        /// Response Details: Success with a SurveyFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetMySurveyAsync(int bookingId, int surveyId);

        /// <summary>
        /// Returns the cover image of a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover image of a participant survey.
        /// Request Flow: ParticipantSurveyController.GetMySurveyImage() -> IParticipantSurveyService.GetMySurveyImageAsync() -> IEventSurveyRepository and IFileHandlerService.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: The file name is read from the database, the bytes from the survey image folder under the service file root; a missing record or file answers NotFound.
        /// Repository Interaction: Calls IEventSurveyRepository.GetMySurveyImageFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetMySurveyImageAsync(int bookingId, int surveyId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a participant's answers to a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey.
        /// Request Flow: ParticipantSurveyController.SaveMySurvey() -> IParticipantSurveyService.SaveMySurveyAsync() -> IEventSurveyRepository.SaveMySurveyAsync().
        /// Validation Details: SurveyAnswersDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Maps the procedure outcome: Created with "Saved successfully.", NotFound, Conflict for a second answer or a survey that is not open,
        /// UnprocessableEntity for a required question left unanswered or an answer that is not one of the options.
        /// Repository Interaction: Calls IEventSurveyRepository.SaveMySurveyAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveMySurveyAsync(int bookingId, int surveyId, SurveyAnswersDTO input);

        #endregion POST Methods
    }
}
