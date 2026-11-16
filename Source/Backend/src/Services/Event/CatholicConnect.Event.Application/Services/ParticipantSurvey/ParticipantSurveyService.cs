namespace CatholicConnect.Event.Application.Services.ParticipantSurvey
{
    /// <summary>
    /// Business-logic implementation of IParticipantSurveyService for the Event microservice (decisions P9-7 and P9-8): the surveys a participant with a Confirmed booking
    /// answers in the participant portal, once per survey and event.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the participant surveys, maps the typed procedure outcomes (SurveySaveStatus) to catalog messages and explicit status codes, reads
    ///   the survey image files under the service file root and logs failures; the participant is the one of the participant token (UserContextData.UserId).
    /// </summary>
    public class ParticipantSurveyService(IEventSurveyRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ParticipantSurveyService> logger): IParticipantSurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns the surveys a participant may answer for a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys list of a booking in My Events.
        /// Request Flow: ParticipantSurveyController.GetMySurveys() -> ParticipantSurveyService.GetMySurveyListAsync() -> IEventSurveyRepository.GetMySurveyListAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant, or one that is not Confirmed, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IEventSurveyRepository.GetMySurveyListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a MySurveyListResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>ResultArgs containing the surveys.</returns>
        public async Task<ResultArgs> GetMySurveyListAsync(int bookingId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var list = await repository.GetMySurveyListAsync(bookingId);
                    result.StatusCode = list is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = list is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = list;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetMySurveysFailed, bookingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one survey of a Confirmed booking with the participant's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey (read only once answered).
        /// Request Flow: ParticipantSurveyController.GetMySurvey() -> ParticipantSurveyService.GetMySurveyAsync() -> IEventSurveyRepository.GetMySurveyAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant or one that is not Confirmed, a survey not of the event, or one that is not Published and not yet answered, answers
        /// NotFound with "No Record Found.".
        /// Repository Interaction: Calls IEventSurveyRepository.GetMySurveyAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a SurveyFormResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetMySurveyAsync(int bookingId, int surveyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var form = await repository.GetMySurveyAsync(bookingId, surveyId);
                    result.StatusCode = form is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = form is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = form;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetMySurveyFailed, surveyId, bookingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cover image of a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The cover image of a participant survey.
        /// Request Flow: ParticipantSurveyController.GetMySurveyImage() -> ParticipantSurveyService.GetMySurveyImageAsync() -> IEventSurveyRepository.GetMySurveyImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: The file name is read from the database, the bytes from EventFilePaths.SurveyFolder under the service file root; a missing record or file answers
        /// NotFound (a record whose file is missing is logged).
        /// Repository Interaction: Calls IEventSurveyRepository.GetMySurveyImageFileNameAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetMySurveyImageAsync(int bookingId, int surveyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var found = await repository.GetMySurveyImageFileNameAsync(bookingId, surveyId);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.SurveyFolder, found.FileName);
                    if (found.FileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.EventFileMissing, found.FileName, surveyId);
                    }

                    if (found.FileName is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(found.FileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : EventFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetMySurveyImageFailed, surveyId, bookingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a participant's answers to a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey.
        /// Request Flow: ParticipantSurveyController.SaveMySurvey() -> ParticipantSurveyService.SaveMySurveyAsync() -> IEventSurveyRepository.SaveMySurveyAsync().
        /// Validation Details: SurveyAnswersDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Maps the procedure outcome: Created with "Saved Successfully.", NotFound, Conflict for a second answer or a survey that is not open,
        /// UnprocessableEntity for a required question left unanswered or an answer that is not one of the options.
        /// Repository Interaction: Calls IEventSurveyRepository.SaveMySurveyAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The answers.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveMySurveyAsync(int bookingId, int surveyId, SurveyAnswersDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.SaveMySurveyAsync(bookingId, surveyId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (SurveySaveStatus)saved.Result switch
                    {
                        SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SurveySaveStatus.Exists => (ErrorCodes.Conflict, EventMessages.SurveyAlreadyAnswered),
                        SurveySaveStatus.NotPublished => (ErrorCodes.Conflict, EventMessages.SurveyNotOpen),
                        SurveySaveStatus.RequiredUnanswered => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyRequiredUnanswered),
                        SurveySaveStatus.InvalidReference => (ErrorCodes.UnprocessableEntity, EventMessages.SurveyAnswerNotAllowed),
                        SurveySaveStatus.Done or SurveySaveStatus.NoRecipient or SurveySaveStatus.Limit or SurveySaveStatus.Locked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveMySurveyFailed, surveyId, bookingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
