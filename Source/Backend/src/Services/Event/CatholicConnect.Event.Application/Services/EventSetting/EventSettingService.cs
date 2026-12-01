namespace CatholicConnect.Event.Application.Services.EventSetting
{
    /// <summary>
    /// Business-logic implementation of IEventSettingService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Event Settings page, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures.
    /// </summary>
    public class EventSettingService(IEventSettingRepository repository, UserContextData userContext, ILogger<EventSettingService> logger): IEventSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Event Settings page.
        /// Request Flow: EventSettingController.GetEventSetting() -> EventSettingService.GetEventSettingAsync() -> IEventSettingRepository.GetEventSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IEventSettingRepository.GetEventSettingAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the settings; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetEventSettingAsync(int eventId)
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
                    var row = await repository.GetEventSettingAsync(eventId);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetEventSettingFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the module switches of one event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Event Settings page.
        /// Request Flow: EventSettingController.UpdateEventSetting() -> EventSettingService.UpdateEventSettingAsync() -> IEventSettingRepository.UpdateEventSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict (EventSettingsLocked) for a Completed event, whatever switches are sent.
        /// Repository Interaction: Calls IEventSettingRepository.UpdateEventSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The nine switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateEventSettingAsync(int eventId, EventSettingDTO input)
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
                    var saved = await repository.UpdateEventSettingAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = (EventSaveStatus)saved.Result switch
                    {
                        EventSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        EventSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        EventSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventSettingsLocked),
                        EventSaveStatus.NameExists or EventSaveStatus.LookupInvalid or EventSaveStatus.CoordinatorInvalid or EventSaveStatus.InUse or EventSaveStatus.DateInvalid or EventSaveStatus.NotStarted or EventSaveStatus.ImageLimit or EventSaveStatus.NotUpcoming or EventSaveStatus.CurrencyInvalid or EventSaveStatus.CurrencyLocked or EventSaveStatus.OngoingNotStarted or EventSaveStatus.Archived => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateEventSettingFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
