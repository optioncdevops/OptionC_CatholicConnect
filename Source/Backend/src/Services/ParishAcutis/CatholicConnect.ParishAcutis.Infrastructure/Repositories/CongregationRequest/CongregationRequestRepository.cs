namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.CongregationRequest
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationRequestRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationRequest_Manage (actions 3 to 6) through IDapperHandler; the reviewer comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregation Requests list.
        /// Request Flow: ICongregationRequestService.GetRequestListAsync() -> ICongregationRequestRepository.GetRequestListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the status, type and diocese filters as given (no diocese = every diocese); page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationRequestListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationRequestListResult>> GetRequestListAsync(CongregationRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, query.CongregationType, DbType.Byte);
            parameters.Add(Params.CongregationRequest.Status, query.Status, DbType.Byte);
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

        /// <summary>
        /// Reads one request and the similar congregations of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the review page.
        /// Request Flow: ICongregationRequestService.GetRequestByIdAsync() -> ICongregationRequestRepository.GetRequestByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No diocese or type scope (the Acutis review sees every request); an unknown request gives null.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Six (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The request and up to ten similar congregations, or null.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The review data or null.</returns>
        public async Task<CongregationRequestDetailResult?> GetRequestByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync<CongregationRequestDetailResult?>(StoredProcedure.CongregationRequestManage, parameters, async grid =>
            {
                var request = await grid.ReadFirstOrDefaultAsync<CongregationRequestResult>();
                var similar = await grid.ReadAsync<CongregationSimilarResult>();
                return request is null ? null : new CongregationRequestDetailResult { Request = request, SimilarCongregations = [.. similar] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a request: as a new congregation or linked to an existing one, with the presence of the requesting diocese, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve As New and Link To Existing buttons of the review page.
        /// Request Flow: ICongregationRequestService.ApproveRequestAsync() -> ICongregationRequestRepository.ApproveRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy (the reviewer); the procedure refuses a request that is not pending, a linked congregation of the
        /// other type or inactive, and a new congregation whose name exists in the type.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Three (approve) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the result code, the congregation and the presence.
        /// </remarks>
        /// <param name="input">The request and the congregation it is linked to (null for a new one).</param>
        /// <returns>The outcome of the approval.</returns>
        public async Task<CongregationRequestApproveResult> ApproveRequestAsync(CongregationRequestApproveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CongregationRequestApproveResult>(StoredProcedure.CongregationRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Rejects a request with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the review page.
        /// Request Flow: ICongregationRequestService.RejectRequestAsync() -> ICongregationRequestRepository.RejectRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy (the reviewer); the procedure refuses a request that is not pending or a missing note.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Four (reject) through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationRequestSaveStatus.
        /// </remarks>
        /// <param name="input">The request and the note.</param>
        /// <returns>The outcome of the rejection.</returns>
        public async Task<int> RejectRequestAsync(CongregationRequestRejectDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationRequest.ReviewNote, input.ReviewNote, DbType.String, size: CongregationLimits.ReviewNoteMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
