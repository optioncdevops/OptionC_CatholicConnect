namespace CatholicConnect.Event.Application.Services.ParticipantNotification
{
    /// <summary>
    /// Business-logic implementation of IParticipantNotificationService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the participant's notifications; the participant is UserContextData.UserId of the participant token (decision P5-13).
    /// </summary>
    public class ParticipantNotificationService(IParticipantNotificationRepository repository, UserContextData userContext, ILogger<ParticipantNotificationService> logger): IParticipantNotificationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the participant's notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page.
        /// Request Flow: ParticipantNotificationController.GetNotifications() -> ParticipantNotificationService.GetNotificationListAsync() -> IParticipantNotificationRepository.
        /// Validation Details: ParticipantPageQueryDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IParticipantNotificationRepository.GetNotificationListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetNotificationListAsync(ParticipantPageQueryDTO query)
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
                    result.ResultData = await repository.GetNotificationListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantNotificationFailed, nameof(GetNotificationListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the unread count and the latest five notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the portal header.
        /// Request Flow: ParticipantNotificationController.GetNotificationSummary() -> ParticipantNotificationService.GetNotificationSummaryAsync() -> IParticipantNotificationRepository.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: None besides wrapping the answer.
        /// Repository Interaction: Calls IParticipantNotificationRepository.GetNotificationSummaryAsync().
        /// Response Details: Success with a NotificationSummaryResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        public async Task<ResultArgs> GetNotificationSummaryAsync()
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
                    result.ResultData = await repository.GetNotificationSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantNotificationFailed, nameof(GetNotificationSummaryAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a notification of the participant read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: ParticipantNotificationController.MarkNotificationRead() -> ParticipantNotificationService.MarkNotificationReadAsync() -> IParticipantNotificationRepository.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A notification of another participant (0) answers NotFound "No Record Found.".
        /// Repository Interaction: Calls IParticipantNotificationRepository.MarkNotificationReadAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkNotificationReadAsync(int id)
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
                    var outcome = await repository.MarkNotificationReadAsync(id);
                    result.StatusCode = outcome.Result == (int)TicketingSaveStatus.Done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = outcome.Result == (int)TicketingSaveStatus.Done ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.ParticipantNotificationFailed, nameof(MarkNotificationReadAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
