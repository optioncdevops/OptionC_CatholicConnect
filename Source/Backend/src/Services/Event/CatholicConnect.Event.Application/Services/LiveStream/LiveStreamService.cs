namespace CatholicConnect.Event.Application.Services.LiveStream
{
    /// <summary>
    /// Business-logic implementation of ILiveStreamService for the Event microservice (link-only, decision EV7: no Zoom API, no key, no SDK signature).
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Live Streaming page and the participant join links, maps the typed procedure outcomes (OperationsSaveStatus) to catalog
    ///   messages and explicit status codes and logs failures; the parish, the staff user and the participant are the ones of the token (in the repository).
    /// </summary>
    public class LiveStreamService(ILiveStreamRepository repository, UserContextData userContext, ILogger<LiveStreamService> logger): ILiveStreamService
    {
        #region GET Methods

        /// <summary>
        /// Returns the live streams of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Live Streaming page (the online flag, the time zone and the event's start and end for the form).
        /// Request Flow: LiveStreamController.GetLiveStreams() -> LiveStreamService.GetLiveStreamListAsync() -> ILiveStreamRepository.GetLiveStreamListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No Record Found."; the list is bounded at 50 streams (rule 0.28.2).
        /// Repository Interaction: Calls ILiveStreamRepository.GetLiveStreamListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the LiveStreamListResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the list.</returns>
        public async Task<ResultArgs> GetLiveStreamListAsync(int eventId)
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
                    var list = await repository.GetLiveStreamListAsync(eventId);
                    result.StatusCode = list is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = list is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = list;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetLiveStreamsFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one live stream of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: LiveStreamController.GetLiveStreamById() -> LiveStreamService.GetLiveStreamByIdAsync() -> ILiveStreamRepository.GetLiveStreamByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A stream of another event or parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ILiveStreamRepository.GetLiveStreamByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the LiveStreamResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>ResultArgs containing the live stream.</returns>
        public async Task<ResultArgs> GetLiveStreamByIdAsync(int eventId, int id)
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
                    var row = await repository.GetLiveStreamByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetLiveStreamByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the live streams of the event of a Confirmed booking of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The join links of My Events in the participant portal (phase 5 item E-A.42, decision P7-12).
        /// Request Flow: ParticipantBookingController.GetMyLiveStreams() -> LiveStreamService.GetMyLiveStreamsAsync() -> ILiveStreamRepository.GetParticipantLiveStreamsAsync().
        /// Validation Details: The request must carry a participant (UserContextData.UserId of the participant token).
        /// Business Logic: A booking of another participant, or one that is Pending Payment or Cancelled, answers NotFound with "No Record Found."; the join link and the
        /// passcode reach only a participant with a Confirmed booking.
        /// Repository Interaction: Calls ILiveStreamRepository.GetParticipantLiveStreamsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the ParticipantLiveStreamResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>ResultArgs containing the streams.</returns>
        public async Task<ResultArgs> GetMyLiveStreamsAsync(int bookingId)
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
                    var streams = await repository.GetParticipantLiveStreamsAsync(bookingId);
                    result.StatusCode = streams is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = streams is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = streams;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetMyLiveStreamsFailed, bookingId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a live stream to an online event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: LiveStreamController.SaveLiveStream() -> LiveStreamService.AddLiveStreamAsync() -> ILiveStreamRepository.AddLiveStreamAsync().
        /// Validation Details: LiveStreamDTOValidator ran before the action (https link, lengths, end after start); the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", NotFound for an event that is not of the parish, Conflict for a
        /// Completed event, an event that is not online or the 50-stream limit, UnprocessableEntity for a stream that is not within the event's start and end.
        /// Repository Interaction: Calls ILiveStreamRepository.AddLiveStreamAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddLiveStreamAsync(int eventId, LiveStreamDTO input)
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
                    var saved = await repository.AddLiveStreamAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.LiveStreamOutsideEvent),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.Limit => (ErrorCodes.Conflict, EventMessages.LiveStreamLimit),
                        OperationsSaveStatus.NotOnline => (ErrorCodes.Conflict, EventMessages.LiveStreamNotOnline),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.ModuleDisabled or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveLiveStreamFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form (the row only; no second meeting is created, legacy defect 18).
        /// Request Flow: LiveStreamController.UpdateLiveStream() -> LiveStreamService.UpdateLiveStreamAsync() -> ILiveStreamRepository.UpdateLiveStreamAsync().
        /// Validation Details: LiveStreamDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for an event or stream that is not of the parish, Conflict for a
        /// Completed event or an event that is not online, UnprocessableEntity for a stream that is not within the event's start and end.
        /// Repository Interaction: Calls ILiveStreamRepository.UpdateLiveStreamAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <param name="input">The live stream.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateLiveStreamAsync(int eventId, int id, LiveStreamDTO input)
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
                    var saved = await repository.UpdateLiveStreamAsync(eventId, id, input);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)saved.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.LiveStreamOutsideEvent),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.NotOnline => (ErrorCodes.Conflict, EventMessages.LiveStreamNotOnline),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.ModuleDisabled or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateLiveStreamFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a live stream.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a live stream.
        /// Request Flow: LiveStreamController.DeleteLiveStream() -> LiveStreamService.DeleteLiveStreamAsync() -> ILiveStreamRepository.DeleteLiveStreamAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted Successfully.", NotFound, Conflict for a Completed event.
        /// Repository Interaction: Calls ILiveStreamRepository.DeleteLiveStreamAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The live stream identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteLiveStreamAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteLiveStreamAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (OperationsSaveStatus)deleted.Result switch
                    {
                        OperationsSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        OperationsSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        OperationsSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        OperationsSaveStatus.Exists or OperationsSaveStatus.LookupInvalid or OperationsSaveStatus.UserInvalid or OperationsSaveStatus.DateInvalid or OperationsSaveStatus.Limit or OperationsSaveStatus.ModuleDisabled or OperationsSaveStatus.AllottedBelowExpenses or OperationsSaveStatus.OverBalance or OperationsSaveStatus.NotOnline => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteLiveStreamFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
