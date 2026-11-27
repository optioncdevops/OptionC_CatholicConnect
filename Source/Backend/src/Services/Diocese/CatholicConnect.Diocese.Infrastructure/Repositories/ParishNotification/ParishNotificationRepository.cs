namespace CatholicConnect.Diocese.Infrastructure.Repositories.ParishNotification
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishNotificationRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_ParishNotification_Manage through IDapperHandler, limited to UserContextData.DioceseId and stamped with UserContextData.UserId; only Result DTOs leave this layer.
    /// </summary>
    public class ParishNotificationRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishNotificationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish notifications of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the notification list.
        /// Request Flow: IParishNotificationService.GetParishNotificationListAsync() -> ParishNotificationRepository.GetParishNotificationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given (the procedure maps the sort through a whitelist) and the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Three (list) through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: A PagedResult of ParishNotificationSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishNotificationSummaryResult>> GetParishNotificationListAsync(ParishNotificationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishNotificationManage, parameters, async grid => new PagedResult<ParishNotificationSummaryResult>
            {
                Items = [.. await grid.ReadAsync<ParishNotificationSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one parish notification of the diocese with its text and its target parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only dialog of a notification.
        /// Request Flow: IParishNotificationService.GetParishNotificationByIdAsync() -> ParishNotificationRepository.GetParishNotificationByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token, so a notification of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the row, then the parishes).
        /// Response Details: The notification, or null.
        /// </remarks>
        /// <param name="id">The notification identifier.</param>
        /// <returns>The notification or null.</returns>
        public async Task<ParishNotificationResult?> GetParishNotificationByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var notification = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishNotificationManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<ParishNotificationResult>();
                var parishes = await grid.ReadAsync<ParishNotificationParishResult>();
                row?.Parishes = [.. parishes];
                return row;
            }, CommandType.StoredProcedure);
            return notification;
        }

        /// <summary>
        /// Reads the lists of the notification form: the vicariates and the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate select and the parish picker of the form.
        /// Request Flow: IParishNotificationService.GetParishNotificationOptionsAsync() -> ParishNotificationRepository.GetParishNotificationOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token; both lists are bounded to one diocese and are returned whole.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync (the vicariates, then the parishes).
        /// Response Details: The vicariates and the parishes, by name.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<ParishNotificationOptionsResult> GetParishNotificationOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishNotificationManage, parameters, async grid => new ParishNotificationOptionsResult
            {
                Vicariates = [.. await grid.ReadAsync<ParishNotificationVicariateOptionResult>()],
                Parishes = [.. await grid.ReadAsync<ParishNotificationParishOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a notification to the parishes of the diocese: saves it and delivers one bell notification to every recipient user, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the send form.
        /// Request Flow: IParishNotificationService.AddParishNotificationAsync() -> ParishNotificationRepository.AddParishNotificationAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the vicariate, the parishes and the recipients.
        /// Business Logic: Passes the diocese of the token, the signed-in user as CreatedBy (the sender), the start and end dates (date only) and the chosen parishes as a JSON array.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.One (insert and deliver) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -2 (vicariate), -3 (parish), -4 (no recipient).
        /// </remarks>
        /// <param name="input">The values of the notification.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddParishNotificationAsync(ParishNotificationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: ParishNotificationLimits.TitleMaxLength);
            parameters.Add(Params.Common.Content, input.Content, DbType.String, size: ParishNotificationLimits.ContentMaxLength);
            parameters.Add(Params.ParishNotification.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.ParishNotification.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.ParishNotification.ToAdministrators, input.ToAdministrators, DbType.Boolean);
            parameters.Add(Params.ParishNotification.ToStaff, input.ToStaff, DbType.Boolean);
            parameters.Add(Params.ParishNotification.Scope, (byte)input.Scope, DbType.Byte);
            parameters.Add(Params.Common.VicariateId, input.VicariateId, DbType.Int32);
            parameters.Add(Params.Common.ParishIds, CommonMethods.SerializeObject(input.ParishIds), DbType.String);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ParishNotificationManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a parish notification of the diocese and removes it from the recipients' bells.
        /// </summary>
        /// <remarks>
        /// Purpose: The cancel action of the list.
        /// Request Flow: IParishNotificationService.CancelParishNotificationAsync() -> ParishNotificationRepository.CancelParishNotificationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token and the signed-in user as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ParishNotificationManage with ActionId DefaultNumber.Two (cancel) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or AlreadyCancelled.
        /// </remarks>
        /// <param name="input">The identifier of the notification.</param>
        /// <returns>The outcome.</returns>
        public async Task<ParishNotificationSaveStatus> CancelParishNotificationAsync(ParishNotificationCancelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ParishNotificationManage, parameters, CommandType.StoredProcedure);
            return (ParishNotificationSaveStatus)status;
        }

        #endregion PUT Methods
    }
}
