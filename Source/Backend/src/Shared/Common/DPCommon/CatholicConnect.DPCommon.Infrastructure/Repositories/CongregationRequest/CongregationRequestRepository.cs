namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationRequest
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationRequestRepository for the DPCommon library (a diocese's requests for a new congregation).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationRequest_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the
    ///   request; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's requests of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Requests tab.
        /// Request Flow: ICongregationRequestService.GetListAsync() -> ICongregationRequestRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The diocese and type are always passed, so another diocese's requests never appear; pending first, then newest, unless a sort is given.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationRequestListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationRequestListResult>> GetListAsync(CongregationType type, CongregationRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationRequestManage, parameters, async grid => new PagedResult<CongregationRequestListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationRequestListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a request for a new congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send button of the Request New Congregation dialog.
        /// Request Flow: ICongregationRequestService.AddAsync() -> ICongregationRequestRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a second pending request of the diocese, type and name (-99), a congregation of that name already present in the
        /// diocese (-98) and Clerical Or Lay on a women's request (-93); it stores the canonical right, form and Clerical Or Lay (script 484); the requester is the
        /// signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, type);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.NameMaxLength);
            parameters.Add(Params.CongregationRequest.Abbreviation, input.Abbreviation, DbType.String, size: CongregationLimits.AbbreviationMaxLength);
            parameters.Add(Params.CongregationRequest.ProvinceName, input.ProvinceName, DbType.String, size: CongregationLimits.ProvinceNameMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: CongregationLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.RequestNotesMaxLength);
            parameters.Add(Params.CongregationRequest.CanonicalRight, input.CanonicalRight, DbType.Byte);
            parameters.Add(Params.CongregationRequest.InstituteForm, input.InstituteForm, DbType.Byte);
            parameters.Add(Params.CongregationRequest.IsClerical, input.IsClerical, DbType.Boolean);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationRequestManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a pending request of the diocese and type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw action of the My Requests tab.
        /// Request Flow: ICongregationRequestService.WithdrawAsync() -> ICongregationRequestRepository.WithdrawAsync() -> SQL Server.
        /// Validation Details: None; the identifier was validated before the action ran.
        /// Business Logic: A request of another diocese or type is not found (0); one that is no longer pending is refused (-97).
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Two (withdraw) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 withdrawn, 0 not found, -97 not pending.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request identifier.</param>
        /// <returns>The outcome code.</returns>
        public async Task<int> WithdrawAsync(CongregationType type, CongregationRequestIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, type);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationRequestManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the type of the menu.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, CongregationType type)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            return parameters;
        }

        #endregion Helpers
    }
}
