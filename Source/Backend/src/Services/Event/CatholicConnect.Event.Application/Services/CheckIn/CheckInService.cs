namespace CatholicConnect.Event.Application.Services.CheckIn
{
    /// <summary>
    /// Business-logic implementation of ICheckInService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Check-In page, maps the typed procedure outcomes (AttendeeSaveStatus) to catalog messages and explicit status codes and hands the
    ///   attendee back with a check-in answer (also with an already-checked-in refusal) so the scan screen can say who; the staff user is the signed-in user's (stamped by the
    ///   procedure), never a value of the request.
    /// </summary>
    public class CheckInService(IAttendeeRepository repository, UserContextData userContext, ILogger<CheckInService> logger): ICheckInService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees of an event for the check-in page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check-In page list with the check-in status filter.
        /// Request Flow: CheckInController.GetCheckIns() -> CheckInService.GetCheckInListAsync() -> IAttendeeRepository.GetAttendeeListAsync().
        /// Validation Details: AttendeeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The same list as the Attendees page; an event of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IAttendeeRepository.GetAttendeeListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCheckInListAsync(AttendeeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    var page = await repository.GetAttendeeListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetAttendeesFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Checks an attendee in by the attendee code typed or scanned into the scan box.
        /// </summary>
        /// <remarks>
        /// Purpose: The scan box.
        /// Request Flow: CheckInController.CheckIn() -> CheckInService.CheckInAsync() -> IAttendeeRepository.CheckInByCodeAsync().
        /// Validation Details: CheckInDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "Checked In Successfully." and the attendee; NotFound with "No Attendee Found For This Code." for a code that is not one of this event; Conflict for an attendee already checked in (-15, with the attendee) or a Completed event (-6).
        /// Repository Interaction: Calls IAttendeeRepository.CheckInByCodeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee code.</param>
        /// <returns>ResultArgs with the outcome and the attendee.</returns>
        public async Task<ResultArgs> CheckInAsync(int eventId, CheckInDTO input)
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
                    var outcome = await repository.CheckInByCodeAsync(eventId, input.AttendeeCode.Trim());
                    (result.StatusCode, result.StatusMessage) = (AttendeeSaveStatus)outcome.Result switch
                    {
                        AttendeeSaveStatus.Done => (ErrorCodes.Success, EventMessages.AttendeeCheckedIn),
                        AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, EventMessages.AttendeeCodeNotFound),
                        AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        AttendeeSaveStatus.AlreadyCheckedIn => (ErrorCodes.Conflict, EventMessages.AttendeeAlreadyCheckedIn),
                        AttendeeSaveStatus.ParticipantBooking or AttendeeSaveStatus.TicketInvalid or AttendeeSaveStatus.SoldOut or AttendeeSaveStatus.AnswerMissing or AttendeeSaveStatus.AnswerInvalid or AttendeeSaveStatus.NotCheckedIn or AttendeeSaveStatus.RowError => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = outcome.Id > 0 ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.CheckInFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Checks an attendee in by the row action.
        /// </summary>
        /// <remarks>
        /// Purpose: The Check In row action.
        /// Request Flow: CheckInController.CheckInAttendee() -> CheckInService.CheckInAttendeeAsync() -> IAttendeeRepository.CheckInByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: As the check-in by code: Success with the attendee; NotFound; Conflict for an attendee already checked in (with the attendee) or a Completed event.
        /// Repository Interaction: Calls IAttendeeRepository.CheckInByIdAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>ResultArgs with the outcome and the attendee.</returns>
        public async Task<ResultArgs> CheckInAttendeeAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (eventId < 1 || id < 1)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var outcome = await repository.CheckInByIdAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (AttendeeSaveStatus)outcome.Result switch
                    {
                        AttendeeSaveStatus.Done => (ErrorCodes.Success, EventMessages.AttendeeCheckedIn),
                        AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        AttendeeSaveStatus.AlreadyCheckedIn => (ErrorCodes.Conflict, EventMessages.AttendeeAlreadyCheckedIn),
                        AttendeeSaveStatus.ParticipantBooking or AttendeeSaveStatus.TicketInvalid or AttendeeSaveStatus.SoldOut or AttendeeSaveStatus.AnswerMissing or AttendeeSaveStatus.AnswerInvalid or AttendeeSaveStatus.NotCheckedIn or AttendeeSaveStatus.RowError => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = outcome.Id > 0 ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.CheckInFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Undoes the check-in of an attendee.
        /// </summary>
        /// <remarks>
        /// Purpose: The Undo Check-In row action.
        /// Request Flow: CheckInController.UndoCheckIn() -> CheckInService.UndoCheckInAsync() -> IAttendeeRepository.UndoCheckInAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Check-In Undone Successfully." and the attendee; NotFound; Conflict for an attendee who is not checked in (-21) or a Completed event (-6).
        /// Repository Interaction: Calls IAttendeeRepository.UndoCheckInAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>ResultArgs with the outcome and the attendee.</returns>
        public async Task<ResultArgs> UndoCheckInAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (eventId < 1 || id < 1)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var outcome = await repository.UndoCheckInAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (AttendeeSaveStatus)outcome.Result switch
                    {
                        AttendeeSaveStatus.Done => (ErrorCodes.Success, EventMessages.AttendeeCheckInUndone),
                        AttendeeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AttendeeSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        AttendeeSaveStatus.NotCheckedIn => (ErrorCodes.Conflict, EventMessages.AttendeeNotCheckedIn),
                        AttendeeSaveStatus.ParticipantBooking or AttendeeSaveStatus.AlreadyCheckedIn or AttendeeSaveStatus.TicketInvalid or AttendeeSaveStatus.SoldOut or AttendeeSaveStatus.AnswerMissing or AttendeeSaveStatus.AnswerInvalid or AttendeeSaveStatus.RowError => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = outcome.Id > 0 ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.CheckInFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
