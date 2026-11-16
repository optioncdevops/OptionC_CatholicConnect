namespace CatholicConnect.Event.Infrastructure.Interfaces.ParticipantNotification
{
    /// <summary>
    /// Repository interface for the notifications of the signed-in participant in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Event.usp_ParticipantNotification_Manage used by ParticipantNotificationService; the participant is UserContextData.UserId.
    /// </summary>
    public interface IParticipantNotificationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the participant's notifications, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page of the portal.
        /// Request Flow: IParticipantNotificationService.GetNotificationListAsync() -> IParticipantNotificationRepository.GetNotificationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the page as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParticipantNotificationManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParticipantNotificationResult.
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParticipantNotificationResult>> GetNotificationListAsync(ParticipantPageQueryDTO query);

        /// <summary>
        /// Reads the unread count and the latest five notifications of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the portal header.
        /// Request Flow: IParticipantNotificationService.GetNotificationSummaryAsync() -> IParticipantNotificationRepository.GetNotificationSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParticipantNotificationManage with ActionId DefaultNumber.Two (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A NotificationSummaryResult.
        /// </remarks>
        /// <returns>The summary.</returns>
        Task<NotificationSummaryResult> GetNotificationSummaryAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a notification of the participant read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: IParticipantNotificationService.MarkNotificationReadAsync() -> IParticipantNotificationRepository.MarkNotificationReadAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a notification of the participant is changed.
        /// Repository Interaction: Runs StoredProcedure.ParticipantNotificationManage with ActionId DefaultNumber.Three (mark read) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when it is not the participant's.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> MarkNotificationReadAsync(int id);

        #endregion PUT Methods
    }
}
