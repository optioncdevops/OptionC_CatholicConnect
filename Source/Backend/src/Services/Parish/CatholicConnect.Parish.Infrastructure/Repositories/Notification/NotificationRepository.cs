namespace CatholicConnect.Parish.Infrastructure.Repositories.Notification
{
    /// <summary>
    /// Dapper (SQL Server) implementation of INotificationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Notification_Manage through IDapperHandler for the user and the parish of UserContextData (never a user of the request); only Result DTOs
    ///   leave this layer.
    /// </summary>
    public class NotificationRepository(IDapperHandler dapperHandler, UserContextData userContext): INotificationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the user's notifications.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notifications page.
        /// Request Flow: INotificationService.GetNotificationsAsync() -> INotificationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The newest first; the unread only on request.
        /// Repository Interaction: Runs StoredProcedure.NotificationManage with ActionId DefaultNumber.Four (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of NotificationResult.
        /// </remarks>
        /// <param name="query">The paging and the unread filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<NotificationResult>> GetListAsync(NotificationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Notification.UnreadOnly, query.UnreadOnly, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.NotificationManage, parameters, async grid => new PagedResult<NotificationResult>
            {
                Items = [.. await grid.ReadAsync<NotificationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the unread count and the five newest unread notifications of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: The bell of the header.
        /// Request Flow: INotificationService.GetSummaryAsync() -> INotificationRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The count and the rows come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.NotificationManage with ActionId DefaultNumber.Three (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The summary.
        /// </remarks>
        /// <returns>The summary.</returns>
        public async Task<NotificationSummaryResult> GetSummaryAsync()
        {
            var parameters = Scope(DefaultNumber.Three);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.NotificationManage, parameters, async grid => new NotificationSummaryResult
            {
                UnreadCount = await grid.ReadSingleAsync<int>(),
                Latest = [.. await grid.ReadAsync<NotificationResult>()]
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notification of the user read, or every unread one when no identifier is given.
        /// </summary>
        /// <remarks>
        /// Purpose: Opening a notification, and the Mark All Read button.
        /// Request Flow: INotificationService.MarkReadAsync() / MarkAllReadAsync() -> INotificationRepository.MarkReadAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the user's own rows of the parish change (the legacy marked any row by id).
        /// Repository Interaction: Runs StoredProcedure.NotificationManage with ActionId DefaultNumber.One (mark read) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The number of rows marked.
        /// </remarks>
        /// <param name="id">The notification, or null for every unread one.</param>
        /// <returns>The number of rows marked.</returns>
        public async Task<NotificationSaveResult> MarkReadAsync(int? id)
        {
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NotificationSaveResult>(StoredProcedure.NotificationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) one notification of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notifications page.
        /// Request Flow: INotificationService.DeleteAsync() -> INotificationRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the user's own row changes.
        /// Repository Interaction: Runs StoredProcedure.NotificationManage with ActionId DefaultNumber.Two (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 when deleted, else 0.
        /// </remarks>
        /// <param name="id">The notification.</param>
        /// <returns>1 when deleted, else 0.</returns>
        public async Task<NotificationSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<NotificationSaveResult>(StoredProcedure.NotificationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
