namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyTransfer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyTransferRequestRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyTransferRequest_Manage through IDapperHandler for the parish, the user and the role of UserContextData; only Result DTOs leave
    ///   this layer.
    /// </summary>
    public class FamilyTransferRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyTransferRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests the signed-in user's parish sends or receives.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Family Transfers page.
        /// Request Flow: IFamilyTransferRequestService.GetRequestsAsync() -> IFamilyTransferRequestRepository.GetRequestsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Outgoing: the requests of the parish's families; incoming: the requests to the parish once the source approved; none for role 10.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyTransferListResult.
        /// </remarks>
        /// <param name="query">The box, the status filter, the paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyTransferListResult>> GetRequestsAsync(FamilyTransferQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Five);
            parameters.Add(Params.FamilyTransfer.Box, (byte)query.Box, DbType.Byte);
            parameters.Add(Params.FamilyTransfer.Status, query.Status is null ? null : (byte)query.Status, DbType.Byte);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyTransferRequestManage, parameters, async grid => new PagedResult<FamilyTransferListResult>
            {
                Items = [.. await grid.ReadAsync<FamilyTransferListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads a request with the members it moves and its history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the request details of both pages.
        /// Request Flow: IFamilyTransferRequestService.GetRequestAsync() -> IFamilyTransferRequestRepository.GetRequestAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets in one round trip; the procedure answers rows only to the requester, the source or destination staff, or a member of the family.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Four (details) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The details, or null.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The details, or null.</returns>
        public async Task<FamilyTransferDetailResult?> GetRequestAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyTransferRequestManage, parameters, async grid =>
            {
                var request = await grid.ReadFirstOrDefaultAsync<FamilyTransferResult>();
                var members = await grid.ReadAsync<FamilyTransferMemberResult>();
                var history = await grid.ReadAsync<FamilyTransferActionResult>();
                return request is null ? null : new FamilyTransferDetailResult { Request = request, Members = [.. members], History = [.. history] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the requests of the signed-in member's own family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member's Family Transfer page.
        /// Request Flow: IFamilyTransferRequestService.GetMyRequestsAsync() -> IFamilyTransferRequestRepository.GetMyRequestsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The family comes from the token's user (a Member); none for staff.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Six (my family's requests) through IDapperHandler.QueryAsync.
        /// Response Details: The requests, latest first.
        /// </remarks>
        /// <returns>The requests.</returns>
        public async Task<List<MyFamilyTransferResult>> GetMyRequestsAsync()
        {
            var parameters = NewParameters(DefaultNumber.Six);
            var rows = await dapperHandler.QueryAsync<MyFamilyTransferResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads one page of the parishes a family may move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the destination picker of both request forms.
        /// Request Flow: IFamilyTransferRequestService.GetDestinationsAsync() -> IFamilyTransferRequestRepository.GetDestinationsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live main parishes of every diocese (F7) other than the caller's; the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Eleven (destinations) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyTransferDestinationResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyTransferDestinationResult>> GetDestinationsAsync(FamilyTransferDestinationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Eleven);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyTransferRequestManage, parameters, async grid => new PagedResult<FamilyTransferDestinationResult>
            {
                Items = [.. await grid.ReadAsync<FamilyTransferDestinationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the Transfer History of a family of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer History section of the Family History page.
        /// Request Flow: IFamilyTransferRequestService.GetFamilyHistoryAsync() -> IFamilyTransferRequestRepository.GetFamilyHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Every request of the family and every direct transfer made before script 855; staff of the family's parish only.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Twelve (family history) through IDapperHandler.QueryAsync.
        /// Response Details: The movements, latest first.
        /// </remarks>
        /// <param name="familyId">The family.</param>
        /// <returns>The movements.</returns>
        public async Task<List<FamilyTransferRecordResult>> GetFamilyHistoryAsync(int familyId)
        {
            var parameters = NewParameters(DefaultNumber.Twelve);
            parameters.Add(Params.Common.FamilyId, familyId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<FamilyTransferRecordResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a transfer request of parish staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the staff request form (Family Transfers page, Transfer action of the Families page).
        /// Request Flow: IFamilyTransferRequestService.AddRequestAsync() -> IFamilyTransferRequestRepository.AddRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the family, the destination and the active request, generates the reference and notifies the source parish.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.One (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row and the request identifier.
        /// </remarks>
        /// <param name="input">The family and the request fields.</param>
        /// <returns>The outcome and the request identifier.</returns>
        public async Task<FamilyTransferSaveResult> AddRequestAsync(FamilyTransferRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewRequestParameters(DefaultNumber.One, input);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a transfer request of the Head of Family for the own family.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the member's request form.
        /// Request Flow: IFamilyTransferRequestService.AddMyRequestAsync() -> IFamilyTransferRequestRepository.AddMyRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: No family is passed: the procedure takes the caller's own family and refuses a member who is not its head.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.One (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row and the request identifier.
        /// </remarks>
        /// <param name="input">The request fields.</param>
        /// <returns>The outcome and the request identifier.</returns>
        public async Task<FamilyTransferSaveResult> AddMyRequestAsync(MyFamilyTransferRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewRequestParameters(DefaultNumber.One, input);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Corrects and resubmits a returned request.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the correction of a returned request.
        /// Request Flow: IFamilyTransferRequestService.UpdateRequestAsync() -> IFamilyTransferRequestRepository.UpdateRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the requester or the source staff, only while Returned; it starts again at the source.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the corrected fields.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyTransferSaveResult> UpdateRequestAsync(FamilyTransferUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewRequestParameters(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Cancels a request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of both pages.
        /// Request Flow: IFamilyTransferRequestService.CancelRequestAsync() -> IFamilyTransferRequestRepository.CancelRequestAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the requester or the source staff, only while pending at the source or returned.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Three (cancel) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyTransferSaveResult> CancelRequestAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Approves a request for the source parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Transfers page (outgoing).
        /// Request Flow: IFamilyTransferRequestService.ApproveRequestAsync() -> IFamilyTransferRequestRepository.ApproveRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the source staff, only while Pending Source; the destination and the requester are notified.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Seven (approve) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyTransferSaveResult> ApproveRequestAsync(FamilyTransferDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewDecisionParameters(DefaultNumber.Seven, input);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Returns a request for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return action of the Family Transfers page.
        /// Request Flow: IFamilyTransferRequestService.ReturnRequestAsync() -> IFamilyTransferRequestRepository.ReturnRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The source staff while Pending Source, the destination staff while Pending Destination; the requester is notified with the reason.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Eight (return) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyTransferSaveResult> ReturnRequestAsync(FamilyTransferReasonDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewDecisionParameters(DefaultNumber.Eight, input);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Rejects a request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Transfers page.
        /// Request Flow: IFamilyTransferRequestService.RejectRequestAsync() -> IFamilyTransferRequestRepository.RejectRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The source staff while Pending Source, the destination staff while Pending Destination; the requester is notified with the reason.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Nine (reject) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyTransferSaveResult> RejectRequestAsync(FamilyTransferReasonDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewDecisionParameters(DefaultNumber.Nine, input);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Accepts a request for the destination parish: the family moves.
        /// </summary>
        /// <remarks>
        /// Purpose: The Accept action of the Family Transfers page (incoming).
        /// Request Flow: IFamilyTransferRequestService.AcceptRequestAsync() -> IFamilyTransferRequestRepository.AcceptRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the destination staff, only while Pending Destination; a code clash refuses it (F6); otherwise the family, its members and their
        /// sign-ins move in one transaction (F21) and the requester, the family and the source parish are notified.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferRequestManage with ActionId DefaultNumber.Ten (accept) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyTransferSaveResult> AcceptRequestAsync(FamilyTransferDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewDecisionParameters(DefaultNumber.Ten, input);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the signed-in user's parish, user and role.
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewParameters(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of an add or a correction: the action, the destination, the trimmed reason, the proposed date and the trimmed remarks.
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <param name="input">The request fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewRequestParameters(DefaultNumber action, FamilyTransferRequestBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(action);
            parameters.Add(Params.FamilyTransfer.ToParishId, input.ToParishId, DbType.Int32);
            parameters.Add(Params.FamilyTransfer.Reason, input.Reason.Trim(), DbType.String, size: FamilyTransferLimits.ReasonMaxLength);
            parameters.Add(Params.FamilyTransfer.ProposedOn, input.ProposedOn?.Date, DbType.Date);
            parameters.Add(Params.FamilyTransfer.Remarks, string.IsNullOrWhiteSpace(input.Remarks) ? null : input.Remarks.Trim(), DbType.String, size: FamilyTransferLimits.RemarksMaxLength);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of a decision: the action, the request and the trimmed note (null when empty).
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <param name="input">The request and the note.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewDecisionParameters(DefaultNumber action, FamilyTransferDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(action);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.FamilyTransfer.Note, string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DbType.String, size: FamilyTransferLimits.NoteMaxLength);
            return parameters;
        }

        /// <summary>
        /// Adds the paging, search and sort of a list query.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        #endregion Helpers
    }
}
