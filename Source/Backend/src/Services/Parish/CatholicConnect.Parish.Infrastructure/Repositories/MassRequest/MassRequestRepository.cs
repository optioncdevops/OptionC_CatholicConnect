namespace CatholicConnect.Parish.Infrastructure.Repositories.MassRequest
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMassRequestRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MassRequest_Manage through IDapperHandler for the parish, the caller and the role of UserContextData (the procedure narrows a caller of
    ///   role 10 to the own member's requests); only Result DTOs leave this layer.
    /// </summary>
    public class MassRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): IMassRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests of the parish and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mass Requests list and the mass request report (feature 75).
        /// Request Flow: IMassRequestService.GetMassRequestsAsync() / report methods -> IMassRequestRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the filters, the search, the sort and the paging as given; the page and the count come in one round trip; a caller of role 10
        /// gets the own requests only (the procedure applies it from @UserId and @RoleId).
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MassRequestListResult.
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MassRequestListResult>> GetListAsync(MassRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.MassRequest.Status, (byte?)query.Status, DbType.Byte);
            parameters.Add(Params.MassRequest.ChurchId, query.ChurchId, DbType.Int32);
            parameters.Add(Params.MassRequest.FromDate, query.FromDate?.Date, DbType.Date);
            parameters.Add(Params.MassRequest.ToDate, query.ToDate?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MassRequestManage, parameters, async grid => new PagedResult<MassRequestListResult>
            {
                Items = [.. await grid.ReadAsync<MassRequestListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of a request.
        /// Request Flow: IMassRequestService.GetMassRequestAsync() -> IMassRequestRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A request of another parish, a deleted one, or for role 10 another member's request is not found.
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The request, or null.
        /// </remarks>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>The request, or null.</returns>
        public async Task<MassRequestResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<MassRequestResult>(StoredProcedure.MassRequestManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the churches of the form and the own member of a caller of role 10.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the mass request form.
        /// Request Flow: IMassRequestService.GetOptionsAsync() -> IMassRequestRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets: the parish and its live mission parishes (the parish first), then the own member (no row for staff).
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Seven (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The churches and the own member.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<MassRequestOptionsResult> GetOptionsAsync()
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MassRequestManage, Scope(DefaultNumber.Seven), async grid => new MassRequestOptionsResult
            {
                Churches = [.. await grid.ReadAsync<LookupResult>()],
                OwnMember = await grid.ReadFirstOrDefaultAsync<MassRequestOwnMemberResult>()
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the members a request can be made for.
        /// </summary>
        /// <remarks>
        /// Purpose: The member picker of the staff form (the legacy filter by family, member name or member code).
        /// Request Flow: IMassRequestService.SearchMembersAsync() -> IMassRequestRepository.SearchMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live, active members of the parish; the search is a prefix of the last name, the code or the family name; the procedure answers no
        /// row to a caller of role 10.
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Eight (member lookup) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MassRequestMemberResult.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MassRequestMemberResult>> SearchMembersAsync(MassRequestMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MassRequestManage, parameters, async grid => new PagedResult<MassRequestMemberResult>
            {
                Items = [.. await grid.ReadAsync<MassRequestMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new request.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form (staff and parishioners).
        /// Request Flow: IMassRequestService.AddMassRequestAsync() -> IMassRequestRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the request with UserContextData.UserId as the creator; for role 10 the procedure replaces the requester with the own member;
        /// the duplicate check (member and first choice date) runs in the procedure's transaction.
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row (the new id or a refusal code).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassRequestSaveResult> AddAsync(MassRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddRequestParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<MassRequestSaveResult>(StoredProcedure.MassRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IMassRequestService.UpdateMassRequestAsync() -> IMassRequestRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the request and its id with UserContextData.UserId as the updater; the procedure refuses a request that is not Requested, not of
        /// the parish or, for role 10, not the own.
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and its identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassRequestSaveResult> UpdateAsync(MassRequestUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddRequestParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<MassRequestSaveResult>(StoredProcedure.MassRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Approves or rejects a request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Reject dialogs of the list (the legacy did this on New Registrations).
        /// Request Flow: IMassRequestService.ApproveMassRequestAsync() / RejectMassRequestAsync() -> IMassRequestRepository.DecideAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the decision with UserContextData.UserId as the decider; the amount of an approval DTO, the reason of a rejection DTO; the
        /// procedure keeps only the value that belongs to the decision and refuses a caller of role 10.
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Six (decide) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the mail values on success.
        /// </remarks>
        /// <param name="input">The request with the amount or the reason.</param>
        /// <param name="status">The decision.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassRequestDecisionResult> DecideAsync(MassRequestDecisionDTO input, MassRequestStatus status)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.MassRequest.Status, (byte)status, DbType.Byte);
            parameters.Add(Params.MassRequest.PaymentAmount, (input as MassRequestApproveDTO)?.PaymentAmount, DbType.Decimal, precision: MassRequestLimits.AmountPrecision, scale: MassRequestLimits.AmountScale);
            parameters.Add(Params.MassRequest.DecisionReason, (input as MassRequestRejectDTO)?.Reason, DbType.String, size: MassRequestLimits.ReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<MassRequestDecisionResult>(StoredProcedure.MassRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a request while it is Requested.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the list (checked on the server; the legacy checked the status in the browser only).
        /// Request Flow: IMassRequestService.DeleteMassRequestAsync() -> IMassRequestRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.UserId is the updater; the procedure refuses a request that is not Requested, not of the parish or, for role 10, not
        /// the own.
        /// Repository Interaction: Runs StoredProcedure.MassRequestManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>The outcome.</returns>
        public async Task<MassRequestSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MassRequestSaveResult>(StoredProcedure.MassRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token, the caller (creator, updater, decider) and the role (role 10 narrows the call to
        /// the own member).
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

        /// <summary>
        /// Adds the columns of an add or update to a parameter set, typed and sized like the procedure's parameters.
        /// </summary>
        /// <param name="parameters">The parameter set.</param>
        /// <param name="input">The request.</param>
        public static void AddRequestParameters(DynamicParameters parameters, MassRequestBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.MassRequest.ChurchId, input.ChurchId, DbType.Int32);
            parameters.Add(Params.MassRequest.RequesterKind, (byte)input.RequesterKind, DbType.Byte);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.MassRequest.FirstName, input.FirstName, DbType.String, size: MassRequestLimits.NameMaxLength);
            parameters.Add(Params.MassRequest.LastName, input.LastName, DbType.String, size: MassRequestLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: MassRequestLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: MassRequestLimits.MobileMaxLength);
            parameters.Add(Params.MassRequest.DedicatedTo, input.DedicatedTo, DbType.String, size: MassRequestLimits.DedicatedToMaxLength);
            parameters.Add(Params.MassRequest.Intention, input.Intention, DbType.String, size: MassRequestLimits.IntentionMaxLength);
            parameters.Add(Params.MassRequest.FirstChoiceDate, input.FirstChoiceDate?.Date, DbType.Date);
            parameters.Add(Params.MassRequest.SecondChoiceDate, input.SecondChoiceDate?.Date, DbType.Date);
            parameters.Add(Params.MassRequest.AdditionalInformation, input.AdditionalInformation, DbType.String, size: MassRequestLimits.AdditionalInformationMaxLength);
        }

        #endregion Helpers
    }
}
