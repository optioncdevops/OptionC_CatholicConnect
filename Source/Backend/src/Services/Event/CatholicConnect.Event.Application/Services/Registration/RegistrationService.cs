namespace CatholicConnect.Event.Application.Services.Registration
{
    /// <summary>
    /// Business-logic implementation of IRegistrationService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Registration Settings and Registration Form pages and maps the typed procedure outcomes (TicketingSaveStatus) to
    ///   catalog messages and explicit status codes; the parish and the user are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class RegistrationService(IRegistrationRepository repository, UserContextData userContext, ILogger<RegistrationService> logger): IRegistrationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the registration settings of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Settings page.
        /// Request Flow: RegistrationController.GetRegistrationSettings() -> RegistrationService.GetRegistrationSettingAsync() -> IRegistrationRepository.GetRegistrationSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound with "No record found."; an event without saved settings answers the defaults (registration off).
        /// Repository Interaction: Calls IRegistrationRepository.GetRegistrationSettingAsync().
        /// Response Details: Success with "Data retrieved successfully." and the settings; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetRegistrationSettingAsync(int eventId)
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
                    var row = await repository.GetRegistrationSettingAsync(eventId);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRegistrationSettingsFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the registration form of an event with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Registration Form page.
        /// Request Flow: RegistrationController.GetRegistrationForm() -> RegistrationService.GetRegistrationFormAsync() -> IRegistrationRepository.GetRegistrationFormAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound with "No record found."; an event without a saved form answers an empty form.
        /// Repository Interaction: Calls IRegistrationRepository.GetRegistrationFormAsync().
        /// Response Details: Success with "Data retrieved successfully." and the form; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        public async Task<ResultArgs> GetRegistrationFormAsync(int eventId)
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
                    var form = await repository.GetRegistrationFormAsync(eventId);
                    result.StatusCode = form is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = form is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = form;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetRegistrationFormFailed, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the registration settings of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Settings page.
        /// Request Flow: RegistrationController.SaveRegistrationSettings() -> RegistrationService.SaveRegistrationSettingAsync() -> IRegistrationRepository.SaveRegistrationSettingAsync().
        /// Validation Details: RegistrationSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Saved successfully." (the legacy text of this page), NotFound, Conflict for a Completed event (-6),
        /// UnprocessableEntity for a period that ends after the event's end date (-5), UnprocessableEntity for a most registrations above the number of participants of the event (-10).
        /// Repository Interaction: Calls IRegistrationRepository.SaveRegistrationSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRegistrationSettingAsync(int eventId, RegistrationSettingDTO input)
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
                    var saved = await repository.SaveRegistrationSettingAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)saved.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.RegistrationPeriodInvalid),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.CapacityExceeded => (ErrorCodes.UnprocessableEntity, EventMessages.RegistrationMaxAboveCapacity),
                        TicketingSaveStatus.Exists or TicketingSaveStatus.LookupInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.ModuleDisabled or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveRegistrationSettingsFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the registration form of an event whole.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Registration Form page.
        /// Request Flow: RegistrationController.SaveRegistrationForm() -> RegistrationService.SaveRegistrationFormAsync() -> IRegistrationRepository.SaveRegistrationFormAsync().
        /// Validation Details: RegistrationFormDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Saved successfully.", NotFound, Conflict for a Completed event (-6), a switched-off Registration
        /// Form module (-9) or questions locked by attendees (-15), UnprocessableEntity for a question that is not of the event (-2).
        /// Repository Interaction: Calls IRegistrationRepository.SaveRegistrationFormAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRegistrationFormAsync(int eventId, RegistrationFormDTO input)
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
                    var saved = await repository.SaveRegistrationFormAsync(eventId, input);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)saved.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.QuestionNotOfEvent),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled),
                        TicketingSaveStatus.QuestionsLocked => (ErrorCodes.Conflict, EventMessages.RegistrationQuestionsLocked),
                        TicketingSaveStatus.Exists or TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveRegistrationFormFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question of the registration form of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a question.
        /// Request Flow: RegistrationController.DeleteRegistrationQuestion() -> RegistrationService.DeleteRegistrationQuestionAsync() -> IRegistrationRepository.DeleteRegistrationQuestionAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Deleted successfully.", NotFound, Conflict for a Completed event or a switched-off module.
        /// Repository Interaction: Calls IRegistrationRepository.DeleteRegistrationQuestionAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The question identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteRegistrationQuestionAsync(int eventId, int id)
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
                    var deleted = await repository.DeleteRegistrationQuestionAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (TicketingSaveStatus)deleted.Result switch
                    {
                        TicketingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        TicketingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        TicketingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        TicketingSaveStatus.ModuleDisabled => (ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled),
                        TicketingSaveStatus.QuestionsLocked => (ErrorCodes.Conflict, EventMessages.RegistrationQuestionsLocked),
                        TicketingSaveStatus.Exists or TicketingSaveStatus.LookupInvalid or TicketingSaveStatus.DateInvalid or TicketingSaveStatus.TicketLimit or TicketingSaveStatus.CapacityExceeded or TicketingSaveStatus.Overlap or TicketingSaveStatus.NotBelowPrice or TicketingSaveStatus.NumbersAboveQuantity or TicketingSaveStatus.QuantityOutsideOrder or TicketingSaveStatus.QuestionsLocked => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteRegistrationQuestionFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
