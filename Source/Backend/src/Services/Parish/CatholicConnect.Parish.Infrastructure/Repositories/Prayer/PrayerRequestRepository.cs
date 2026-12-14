namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPrayerRequestRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_PrayerRequest_Manage and Parish.usp_PrayerChain_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class PrayerRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): IPrayerRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the prayer requests of the parish and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The Prayer Requests list of the staff page.
        /// Request Flow: IPrayerRequestService.GetListAsync() -> IPrayerRequestRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Passes the filters, the search, the sort and the paging as given; the page and the count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.PrayerAdminRequestManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PrayerRequestListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PrayerRequestListResult>> GetListAsync(PrayerRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Audience, (byte?)query.Audience, DbType.Byte);
            parameters.Add(Params.Common.Category, (byte?)query.Category, DbType.Byte);
            parameters.Add(Params.Common.Status, (byte?)query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerAdminRequestManage, parameters, async grid => new PagedResult<PrayerRequestListResult>
            {
                Items = [.. await grid.ReadAsync<PrayerRequestListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one prayer request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The view of a request on the staff page.
        /// Request Flow: IPrayerRequestService.GetByIdAsync() -> IPrayerRequestRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A request of another parish or a deleted one is not found.
        /// Repository Interaction: Runs StoredProcedure.PrayerAdminRequestManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The request, or null.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The request, or null.</returns>
        public async Task<PrayerWallRequestResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<PrayerWallRequestResult>(StoredProcedure.PrayerAdminRequestManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads one page of the prayer chain members of the parish and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The prayer chain list of the staff page.
        /// Request Flow: IPrayerRequestService.GetChainAsync() -> IPrayerRequestRepository.GetChainAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Members of the parish by last name, searched by a prefix of the last or first name.
        /// Repository Interaction: Runs StoredProcedure.PrayerChainManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PrayerChainMemberResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PrayerChainMemberResult>> GetChainAsync(PrayerChainQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerChainManage, parameters, async grid => new PagedResult<PrayerChainMemberResult>
            {
                Items = [.. await grid.ReadAsync<PrayerChainMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to the prayer chain.
        /// </summary>
        /// <remarks>
        /// Purpose: The add action of the prayer chain list.
        /// Request Flow: IPrayerRequestService.AddChainMemberAsync() -> IPrayerRequestRepository.AddChainMemberAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a member who is not a live member of the parish and a member already in the chain.
        /// Repository Interaction: Runs StoredProcedure.PrayerChainManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, -1 (already in the chain) or -2 (not a member of the parish) in Result.
        /// </remarks>
        /// <param name="input">The member.</param>
        /// <returns>The new identifier, or a refusal, in Result.</returns>
        public async Task<PrayerSaveResult> AddChainMemberAsync(PrayerChainMemberDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerChainManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a prayer request.
        /// </summary>
        /// <remarks>
        /// Purpose: Hide, close or reopen a request.
        /// Request Flow: IPrayerRequestService.SetStatusAsync() -> IPrayerRequestRepository.SetStatusAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: Only a live request of the parish is changed.
        /// Repository Interaction: Runs StoredProcedure.PrayerAdminRequestManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (changed) or 0 (not found).
        /// </remarks>
        /// <param name="input">The request and its new status.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> SetStatusAsync(PrayerRequestStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Status, (byte)input.Status, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerAdminRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets whether a prayer request is included in the Mass intentions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass intention switch of the staff page.
        /// Request Flow: IPrayerRequestService.SetMassIntentionAsync() -> IPrayerRequestRepository.SetMassIntentionAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: Only a live request of the parish is changed.
        /// Repository Interaction: Runs StoredProcedure.PrayerAdminRequestManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (changed) or 0 (not found).
        /// </remarks>
        /// <param name="input">The request and the flag.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> SetMassIntentionAsync(PrayerRequestMassIntentionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.PrayerRequest.IncludedInMassIntentions, input.IncludedInMassIntentions, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerAdminRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a prayer request.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the staff page.
        /// Request Flow: IPrayerRequestService.DeleteAsync() -> IPrayerRequestRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a live request of the parish is deleted.
        /// Repository Interaction: Runs StoredProcedure.PrayerAdminRequestManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (deleted) or 0 (not found).
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerAdminRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes a member from the prayer chain.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the prayer chain list.
        /// Request Flow: IPrayerRequestService.RemoveChainMemberAsync() -> IPrayerRequestRepository.RemoveChainMemberAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a chain row of the parish is removed.
        /// Repository Interaction: Runs StoredProcedure.PrayerChainManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result is 1 (removed) or 0 (not found).
        /// </remarks>
        /// <param name="id">The chain row identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<PrayerSaveResult> RemoveChainMemberAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PrayerSaveResult>(StoredProcedure.PrayerChainManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
