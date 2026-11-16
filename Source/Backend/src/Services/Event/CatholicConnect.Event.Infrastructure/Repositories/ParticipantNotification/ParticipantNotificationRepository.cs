namespace CatholicConnect.Event.Infrastructure.Repositories.ParticipantNotification
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParticipantNotificationRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_ParticipantNotification_Manage through IDapperHandler; the participant is UserContextData.UserId (the participant token).
    /// </summary>
    public class ParticipantNotificationRepository(IDapperHandler dapperHandler, UserContextData userContext): IParticipantNotificationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the participant's notifications, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page of the portal.
        /// Request Flow: IParticipantNotificationService.GetNotificationListAsync() -> ParticipantNotificationRepository.GetNotificationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the page as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParticipantNotificationManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParticipantNotificationResult.
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParticipantNotificationResult>> GetNotificationListAsync(ParticipantPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParticipantNotificationManage, parameters, async grid => new PagedResult<ParticipantNotificationResult>
            {
                Items = [.. await grid.ReadAsync<ParticipantNotificationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the unread count and the latest five notifications of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the portal header.
        /// Request Flow: IParticipantNotificationService.GetNotificationSummaryAsync() -> ParticipantNotificationRepository.GetNotificationSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParticipantNotificationManage with ActionId DefaultNumber.Two (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A NotificationSummaryResult.
        /// </remarks>
        /// <returns>The summary.</returns>
        public async Task<NotificationSummaryResult> GetNotificationSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParticipantNotificationManage, parameters, async grid => new NotificationSummaryResult
            {
                UnreadCount = await grid.ReadSingleAsync<int>(),
                Latest = [.. await grid.ReadAsync<ParticipantNotificationResult>()]
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks a notification of the participant read.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification.
        /// Request Flow: IParticipantNotificationService.MarkNotificationReadAsync() -> ParticipantNotificationRepository.MarkNotificationReadAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a notification of the participant is changed.
        /// Repository Interaction: Runs StoredProcedure.ParticipantNotificationManage with ActionId DefaultNumber.Three (mark read) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when it is not the participant's.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> MarkNotificationReadAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.ParticipantNotification.NotificationId, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.ParticipantNotificationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
