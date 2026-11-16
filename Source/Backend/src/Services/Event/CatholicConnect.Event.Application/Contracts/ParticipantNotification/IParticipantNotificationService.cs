namespace CatholicConnect.Event.Application.Contracts.ParticipantNotification
{
    /// <summary>
    /// Service contract of the notifications of the signed-in participant in the Event microservice (decision P5-13): the list, the header bell and mark read.
    /// </summary>
    public interface IParticipantNotificationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the participant's notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page.
        /// Request Flow: ParticipantNotificationController.GetNotifications() -> IParticipantNotificationService.GetNotificationListAsync() -> IParticipantNotificationRepository.
        /// Validation Details: ParticipantPageQueryDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IParticipantNotificationRepository.GetNotificationListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetNotificationListAsync(ParticipantPageQueryDTO query);

        /// <summary>
        /// Returns the unread count and the latest five notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the portal header.
        /// Request Flow: ParticipantNotificationController.GetNotificationSummary() -> IParticipantNotificationService.GetNotificationSummaryAsync() -> IParticipantNotificationRepository.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: None besides wrapping the answer.
        /// Repository Interaction: Calls IParticipantNotificationRepository.GetNotificationSummaryAsync().
        /// Response Details: Success with a NotificationSummaryResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        Task<ResultArgs> GetNotificationSummaryAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a notification of the participant read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: ParticipantNotificationController.MarkNotificationRead() -> IParticipantNotificationService.MarkNotificationReadAsync() -> IParticipantNotificationRepository.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A notification of another participant answers NotFound.
        /// Repository Interaction: Calls IParticipantNotificationRepository.MarkNotificationReadAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkNotificationReadAsync(int id);

        #endregion PUT Methods
    }
}
