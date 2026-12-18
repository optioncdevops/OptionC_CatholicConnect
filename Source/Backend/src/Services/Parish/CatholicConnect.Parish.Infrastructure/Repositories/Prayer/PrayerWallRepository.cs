namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPrayerWallRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_PrayerWall_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class PrayerWallRepository(IDapperHandler dapperHandler, UserContextData userContext): IPrayerWallRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the intentions on the wall and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer wall of the member page.
        /// Request Flow: IPrayerWallService.GetWallAsync() -> IPrayerWallRepository.GetWallAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists the Audience 1, Active, not expired requests of the parish, newest first, with HasPrayed and IsMine of the caller.
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PrayerWallItemResult.
        /// </remarks>
        /// <param name="query">The paging and the category filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PrayerWallItemResult>> GetWallAsync(PrayerWallQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Category, (byte?)query.Category, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerWallManage, parameters, async grid => new PagedResult<PrayerWallItemResult>
            {
                Items = [.. await grid.ReadAsync<PrayerWallItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the figures above the wall.
        /// </summary>
        /// <remarks>
        /// Purpose: The "intentions and prayers offered" line of the member page.
        /// Request Flow: IPrayerWallService.GetSummaryAsync() -> IPrayerWallRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure counts the wall requests, sums their prayers and counts the active prayer chain members of the parish.
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: One summary row.
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<PrayerWallSummaryResult> GetSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var summary = await dapperHandler.QuerySingleAsync<PrayerWallSummaryResult>(StoredProcedure.PrayerWallManage, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the caller's own prayer requests and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The "My prayer requests" list of the member page.
        /// Request Flow: IPrayerWallService.GetMineAsync() -> IPrayerWallRepository.GetMineAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure returns the live requests of the caller in the parish, any audience and status, newest first.
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MyPrayerRequestResult.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MyPrayerRequestResult>> GetMineAsync(PrayerMineQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerWallManage, parameters, async grid => new PagedResult<MyPrayerRequestResult>
            {
                Items = [.. await grid.ReadAsync<MyPrayerRequestResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a prayer request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the request form of the member page.
        /// Request Flow: IPrayerWallService.AddAsync() -> IPrayerWallRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure stores the user and the user's member row of the parish, and gives a wall request an expiry 30 days ahead and stores the status it is given (a wall request of a member waits for approval).
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier in Result.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="status">The first status of the request: Active, or PendingApproval for a wall request that the parish office must approve.</param>
        /// <returns>The new identifier in Result.</returns>
        public async Task<PrayerSaveResult> AddAsync(PrayerWallRequestDTO input, PrayerStatus status)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.PrayerWall.PrayFor, input.PrayFor, DbType.String, size: PrayerLimits.PrayForMaxLength);
            parameters.Add(Params.Common.Category, (byte)input.Category, DbType.Byte);
            parameters.Add(Params.PrayerWall.Intention, input.Intention, DbType.String, size: PrayerLimits.IntentionMaxLength);
            parameters.Add(Params.PrayerWall.PostedAs, input.PostedAs, DbType.String, size: PrayerLimits.PostedAsMaxLength);
            parameters.Add(Params.Common.Audience, (byte)input.Audience, DbType.Byte);
            parameters.Add(Params.PrayerWall.IsAnonymous, input.IsAnonymous, DbType.Boolean);
            parameters.Add(Params.PrayerWall.IncludeInPrayersOfFaithful, input.IncludeInPrayersOfFaithful, DbType.Boolean);
            parameters.Add(Params.Common.Status, (byte)status, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerWallManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records that the caller prayed for a request on the wall.
        /// </summary>
        /// <remarks>
        /// Purpose: The "I prayed" button.
        /// Request Flow: IPrayerWallService.PrayAsync() -> IPrayerWallRepository.PrayAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A toggle: one prayer per user and request, a second press withdraws it; the count changes in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (prayer recorded), 2 (prayer withdrawn) or 0 (not on the wall).
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> PrayAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerWallManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Closes an active request of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The "close" action of "My prayer requests".
        /// Request Flow: IPrayerWallService.CloseAsync() -> IPrayerWallRepository.CloseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the caller's own active request of the parish is closed.
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (closed) or 0 (not found).
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> CloseAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerWallManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a request of the caller (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the member who created the request.
        /// Request Flow: IPrayerWallService.DeleteAsync() -> IPrayerWallRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the caller's own request of the parish is deleted, whatever its status.
        /// Repository Interaction: Runs StoredProcedure.PrayerWallManage with ActionId DefaultNumber.Seven through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (deleted) or 0 (not found).
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerWallManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
