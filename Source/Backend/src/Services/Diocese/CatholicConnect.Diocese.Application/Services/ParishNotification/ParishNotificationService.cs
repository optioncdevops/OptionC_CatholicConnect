namespace CatholicConnect.Diocese.Application.Services.ParishNotification
{
    /// <summary>
    /// Business-logic implementation of IParishNotificationService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the parish half of the Notification page, maps the procedure results to messages and logs failures.
    /// </summary>
    public class ParishNotificationService(IParishNotificationRepository repository, UserContextData userContext, ILogger<ParishNotificationService> logger): IParishNotificationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish notifications of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The notification list.
        /// Request Flow: ParishNotificationController.GetParishNotifications() -> ParishNotificationService.GetParishNotificationListAsync() -> IParishNotificationRepository.GetParishNotificationListAsync().
        /// Validation Details: ParishNotificationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search and sort are passed on as given (the validator owns the limits).
        /// Repository Interaction: Calls IParishNotificationRepository.GetParishNotificationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishNotificationListAsync(ParishNotificationQueryDTO query)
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
                    result.ResultData = await repository.GetParishNotificationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishNotificationsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one parish notification of the diocese with its text and its target parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only dialog of a notification.
        /// Request Flow: ParishNotificationController.GetParishNotification() -> ParishNotificationService.GetParishNotificationByIdAsync() -> IParishNotificationRepository.GetParishNotificationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A notification of another diocese, or one that does not exist, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IParishNotificationRepository.GetParishNotificationByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>ResultArgs containing the notification.</returns>
        public async Task<ResultArgs> GetParishNotificationByIdAsync(int id)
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
                    var notification = await repository.GetParishNotificationByIdAsync(id);
                    result.StatusCode = notification is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = notification is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = notification;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishNotificationFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the notification form: the vicariates and the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate select and the parish picker of the form.
        /// Request Flow: ParishNotificationController.GetParishNotificationOptions() -> ParishNotificationService.GetParishNotificationOptionsAsync() -> IParishNotificationRepository.GetParishNotificationOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the bounded lists are returned whole.
        /// Repository Interaction: Calls IParishNotificationRepository.GetParishNotificationOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetParishNotificationOptionsAsync()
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
                    result.ResultData = await repository.GetParishNotificationOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetParishNotificationOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a notification to parishes of the diocese: every recipient user gets it in the Parish portal's header bell.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the send form.
        /// Request Flow: ParishNotificationController.SaveParishNotification() -> ParishNotificationService.AddParishNotificationAsync() -> IParishNotificationRepository.AddParishNotificationAsync().
        /// Validation Details: ParishNotificationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); -2 a vicariate outside the diocese, -3 a parish outside the diocese and -4 no matching recipient
        /// are UnprocessableEntity with their DioceseMessages text; any other code is "Failed To Save Record.".
        /// Repository Interaction: Calls IParishNotificationRepository.AddParishNotificationAsync().
        /// Response Details: Created with the new id; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddParishNotificationAsync(ParishNotificationDTO input)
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
                    int saved = await repository.AddParishNotificationAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ParishNotificationSaveStatus)saved switch
                    {
                        ParishNotificationSaveStatus.VicariateInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishNotificationVicariateInvalid),
                        ParishNotificationSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishNotificationParishInvalid),
                        ParishNotificationSaveStatus.NoRecipient => (ErrorCodes.UnprocessableEntity, DioceseMessages.ParishNotificationNoRecipient),
                        ParishNotificationSaveStatus.AlreadyCancelled or ParishNotificationSaveStatus.NotFound or ParishNotificationSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveParishNotificationFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a parish notification of the diocese and removes it from the recipients' bells.
        /// </summary>
        /// <remarks>
        /// Purpose: The cancel action of the list.
        /// Request Flow: ParishNotificationController.CancelParishNotification() -> ParishNotificationService.CancelParishNotificationAsync() -> IParishNotificationRepository.CancelParishNotificationAsync().
        /// Validation Details: ParishNotificationCancelDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a notification cancelled before is Conflict with "This Notification Is Already Cancelled.".
        /// Repository Interaction: Calls IParishNotificationRepository.CancelParishNotificationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier of the notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelParishNotificationAsync(ParishNotificationCancelDTO input)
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
                    var status = await repository.CancelParishNotificationAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        ParishNotificationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        ParishNotificationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        ParishNotificationSaveStatus.AlreadyCancelled => (ErrorCodes.Conflict, DioceseMessages.ParishNotificationAlreadyCancelled),
                        ParishNotificationSaveStatus.NoRecipient or ParishNotificationSaveStatus.ParishInvalid or ParishNotificationSaveStatus.VicariateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.CancelParishNotificationFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
