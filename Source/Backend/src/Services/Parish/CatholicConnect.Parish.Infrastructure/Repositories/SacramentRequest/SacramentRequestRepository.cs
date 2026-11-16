namespace CatholicConnect.Parish.Infrastructure.Repositories.SacramentRequest
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISacramentRequestRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_SacramentRequest_Manage through IDapperHandler for the parish and the caller of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SacramentRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): ISacramentRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacramental Requests tab of New Registrations.
        /// Request Flow: ISacramentRequestService.GetRequestsAsync() -> ISacramentRequestRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the filters, the search and the paging; the page and the count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SacramentRequestManage with ActionId DefaultNumber.Three (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SacramentRequestResult.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SacramentRequestResult>> GetListAsync(SacramentRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.SacramentRequest.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.SacramentRequest.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SacramentRequestManage, parameters, async grid => new PagedResult<SacramentRequestResult>
            {
                Items = [.. await grid.ReadAsync<SacramentRequestResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the caller's own requests in the parish, with the corrected entry of each approved request.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Requests page of a parishioner (decision P60).
        /// Request Flow: ISacramentRequestService.GetMyRequestsAsync() -> ISacramentRequestRepository.GetMyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The rows are those of UserContextData.UserId in UserContextData.ParishId (the procedure filters on both); the filters, the search and the
        /// paging are passed; the page and the count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SacramentRequestManage with ActionId DefaultNumber.Four (my requests) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MySacramentRequestResult.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MySacramentRequestResult>> GetMyListAsync(SacramentRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.SacramentRequest.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.SacramentRequest.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SacramentRequestManage, parameters, async grid => new PagedResult<MySacramentRequestResult>
            {
                Items = [.. await grid.ReadAsync<MySacramentRequestResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the caller about an entry of a register.
        /// </summary>
        /// <remarks>
        /// Purpose: The request form of a register entry.
        /// Request Flow: ISacramentRequestService.AddRequestAsync() -> ISacramentRequestRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId and RoleId: a parishioner (role 10) asks about the entries of the own family only (the procedure applies it);
        /// one open request per entry; the pastor gets a notification.
        /// Repository Interaction: Runs StoredProcedure.SacramentRequestManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<SacramentRequestSaveResult> AddAsync(SacramentRequestKind kind, SacramentRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.SacramentRequest.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.SacramentRequest.EntryId, input.EntryId, DbType.Int32);
            parameters.Add(Params.SacramentRequest.RequestFor, input.RequestFor, DbType.Byte);
            parameters.Add(Params.SacramentRequest.Reason, input.Reason, DbType.String, size: SacramentRequestLimits.TextMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentRequestSaveResult>(StoredProcedure.SacramentRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects an open request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Reject actions of the Sacramental Requests tab.
        /// Request Flow: ISacramentRequestService.ApproveAsync() / RejectAsync() -> ISacramentRequestRepository.DecideAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the decider; a request of another parish is not found; the requester gets a notification.
        /// Repository Interaction: Runs StoredProcedure.SacramentRequestManage with ActionId DefaultNumber.Two (decide) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the note.</param>
        /// <param name="state">The decision.</param>
        /// <returns>The outcome.</returns>
        public async Task<SacramentRequestSaveResult> DecideAsync(SacramentRequestDecisionDTO input, SacramentRequestState state)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.SacramentRequest.Status, (byte)state, DbType.Byte);
            parameters.Add(Params.SacramentRequest.DecisionNote, input.Note, DbType.String, size: SacramentRequestLimits.TextMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentRequestSaveResult>(StoredProcedure.SacramentRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the caller (whose role 10 limits the entries to the own family).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
