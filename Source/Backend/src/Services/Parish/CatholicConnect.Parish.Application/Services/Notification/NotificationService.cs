namespace CatholicConnect.Parish.Application.Services.Notification
{
    /// <summary>
    /// Business-logic implementation of INotificationService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the signed-in user's notifications and logs failures; the user and the parish are the token's (the legacy read and marked
    ///   the notifications of a user id sent from the browser).
    /// </summary>
    public class NotificationService(INotificationRepository repository, UserContextData userContext, ILogger<NotificationService> logger): INotificationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the user's notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page.
        /// Request Flow: NotificationController.GetNotifications() -> NotificationService.GetNotificationsAsync() -> INotificationRepository.GetListAsync().
        /// Validation Details: NotificationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The newest first; only the unread ones on request.
        /// Repository Interaction: Calls INotificationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the unread filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetNotificationsAsync(NotificationQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNotificationsFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the unread count and the five newest unread notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the header.
        /// Request Flow: NotificationController.GetNotificationSummary() -> NotificationService.GetSummaryAsync() -> INotificationRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: One round trip; the legacy read the whole list on every page load.
        /// Repository Interaction: Calls INotificationRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the summary; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        public async Task<ResultArgs> GetSummaryAsync()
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
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNotificationsFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notification of the user read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: NotificationController.MarkNotificationRead() -> NotificationService.MarkReadAsync() -> INotificationRepository.MarkReadAsync().
        /// Validation Details: NotificationIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only an unread notification of the user changes; one of another user, or one already read, answers NotFound (the page marks only the unread).
        /// Repository Interaction: Calls INotificationRepository.MarkReadAsync() with the identifier.
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkReadAsync(NotificationIdDTO input)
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
                    var marked = await repository.MarkReadAsync(input.Id);
                    result.StatusCode = marked.Result > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = marked.Result > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MarkNotificationReadFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks every unread notification of the user read.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark All Read button.
        /// Request Flow: NotificationController.MarkAllNotificationsRead() -> NotificationService.MarkAllReadAsync() -> INotificationRepository.MarkReadAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Nothing unread is still a success.
        /// Repository Interaction: Calls INotificationRepository.MarkReadAsync() with no identifier.
        /// Response Details: Success with "Updated Successfully." and the number of rows marked; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome and the number of rows marked.</returns>
        public async Task<ResultArgs> MarkAllReadAsync()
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
                    var marked = await repository.MarkReadAsync(null);
                    result.ResultData = marked.Result;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MarkNotificationReadFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one notification of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notifications page.
        /// Request Flow: NotificationController.DeleteNotification() -> NotificationService.DeleteAsync() -> INotificationRepository.DeleteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A notification of another user is not found (the legacy deleted any row by a bare id).
        /// Repository Interaction: Calls INotificationRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The notification.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var deleted = await repository.DeleteAsync(id);
                    result.StatusCode = deleted.Result > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = deleted.Result > 0 ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteNotificationFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
