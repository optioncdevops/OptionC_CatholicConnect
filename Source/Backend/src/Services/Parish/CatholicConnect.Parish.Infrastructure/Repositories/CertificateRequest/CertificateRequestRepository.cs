namespace CatholicConnect.Parish.Infrastructure.Repositories.CertificateRequest
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICertificateRequestRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_CertificateRequest_Manage through IDapperHandler for the parish, the user and the role of UserContextData, the certificates of a
    ///   new request as the table type Parish.CertificateItemType; only Result DTOs leave this layer.
    /// </summary>
    public class CertificateRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): ICertificateRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the register entries the signed-in member may ask a certificate for.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the certificates table of the New Request form.
        /// Request Flow: ICertificateRequestService.GetEntriesAsync() -> ICertificateRequestRepository.GetEntriesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure applies F4 (the own member; the Head of Family the whole family) and G9 (kinds 1 to 4, live entries, any parish).
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Three (eligible entries) through IDapperHandler.QueryAsync.
        /// Response Details: The eligible entries.
        /// </remarks>
        /// <returns>The eligible entries.</returns>
        public async Task<List<CertificateEntryResult>> GetEntriesAsync()
        {
            var parameters = NewParameters(DefaultNumber.Three);
            var entries = await dapperHandler.QueryAsync<CertificateEntryResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return [.. entries];
        }

        /// <summary>
        /// Reads one page of the certificates of the signed-in user's requests.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the member's Certificate Requests page.
        /// Request Flow: ICertificateRequestService.GetMyItemsAsync() -> ICertificateRequestRepository.GetMyItemsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Five (my items) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CertificateItemResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CertificateItemResult>> GetMyItemsAsync(CertificateRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewListParameters(DefaultNumber.Five, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CertificateRequestManage, parameters, async grid => new PagedResult<CertificateItemResult>
            {
                Items = [.. await grid.ReadAsync<CertificateItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the certificates the signed-in user's parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Certificate Approvals page.
        /// Request Flow: ICertificateRequestService.GetParishItemsAsync() -> ICertificateRequestRepository.GetParishItemsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The items whose issuing parish is the signed-in user's (G10); the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Six (parish items) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CertificateItemResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CertificateItemResult>> GetParishItemsAsync(CertificateRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewListParameters(DefaultNumber.Six, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CertificateRequestManage, parameters, async grid => new PagedResult<CertificateItemResult>
            {
                Items = [.. await grid.ReadAsync<CertificateItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the history of a certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the History dialog of both pages.
        /// Request Flow: ICertificateRequestService.GetHistoryAsync() -> ICertificateRequestRepository.GetHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure answers rows only to the requester or to a staff user of the issuing parish.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Four (history) through IDapperHandler.QueryAsync.
        /// Response Details: The actions, latest first.
        /// </remarks>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The actions.</returns>
        public async Task<List<CertificateHistoryResult>> GetHistoryAsync(int itemId)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            var history = await dapperHandler.QueryAsync<CertificateHistoryResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return [.. history];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a certificate request of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the New Request form.
        /// Request Flow: ICertificateRequestService.AddRequestAsync() -> ICertificateRequestRepository.AddRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the certificates go as the table type Parish.CertificateItemType (each entry once).
        /// Business Logic: The procedure checks every entry (eligible, no open request), generates the reference and notifies the issuing parishes in one transaction.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.One (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row and the request identifier.
        /// </remarks>
        /// <param name="input">The purpose, the remarks and the certificates.</param>
        /// <returns>The outcome and the request identifier.</returns>
        public async Task<CertificateRequestSaveResult> AddRequestAsync(CertificateRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var items = ToItemTable(input.Items);
            var parameters = NewParameters(DefaultNumber.One);
            parameters.Add(Params.CertificateRequest.Purpose, input.Purpose.Trim(), DbType.String, size: CertificateRequestLimits.PurposeMaxLength);
            parameters.Add(Params.CertificateRequest.Remarks, string.IsNullOrWhiteSpace(input.Remarks) ? null : input.Remarks.Trim(), DbType.String, size: CertificateRequestLimits.RemarksMaxLength);
            parameters.Add(Params.CertificateRequest.Items, items.AsTableValuedParameter(StoredProcedure.CertificateItemType));
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Issues a single-use view ticket for an approved certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: The View Certificate action of the member's page (F9).
        /// Request Flow: ICertificateRequestService.IssueTicketAsync() -> ICertificateRequestRepository.IssueTicketAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure issues a ticket valid for 2 minutes only for an Approved item of the caller's own request; the Report API claims it.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Ten (issue ticket) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome, the ticket, the kind and the layout code.
        /// </remarks>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The outcome, the ticket, the kind and the layout code.</returns>
        public async Task<CertificateTicketResult> IssueTicketAsync(int itemId)
        {
            var parameters = NewParameters(DefaultNumber.Ten);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTicketResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the member's page.
        /// Request Flow: ICertificateRequestService.CancelItemAsync() -> ICertificateRequestRepository.CancelItemAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the requester, only while Pending (under a lock of the item).
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Two (cancel) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateRequestSaveResult> CancelItemAsync(int itemId)
        {
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Approves a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Certificate Approvals page.
        /// Request Flow: ICertificateRequestService.ApproveItemAsync() -> ICertificateRequestRepository.ApproveItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the issuing parish, only while Pending; the requester is notified.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Seven (approve) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The certificate and the optional note.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateRequestSaveResult> ApproveItemAsync(CertificateItemDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewNoteParameters(DefaultNumber.Seven, input);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Rejects a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Certificate Approvals page.
        /// Request Flow: ICertificateRequestService.RejectItemAsync() -> ICertificateRequestRepository.RejectItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the issuing parish, only while Pending; the requester is notified with the reason.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Eight (reject) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateRequestSaveResult> RejectItemAsync(CertificateItemReasonDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewNoteParameters(DefaultNumber.Eight, input);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reissues a viewed certificate issued by the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reissue action of the Certificate Approvals page (F10).
        /// Request Flow: ICertificateRequestService.ReissueItemAsync() -> ICertificateRequestRepository.ReissueItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure allows only an Admin (1) or Pastor (6) of the issuing parish (the role of the token), only a Viewed item; the history keeps the reason.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Nine (reissue) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateRequestSaveResult> ReissueItemAsync(CertificateItemReasonDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewNoteParameters(DefaultNumber.Nine, input);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Returns a pending certificate issued by the signed-in user's parish for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return action of the Certificate Approvals page.
        /// Request Flow: ICertificateRequestService.ReturnItemAsync() -> ICertificateRequestRepository.ReturnItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the issuing parish (not role 10), only while Pending; the item goes to Returned For Correction and the requester is notified.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Thirteen (return) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateRequestSaveResult> ReturnItemAsync(CertificateItemReasonDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewNoteParameters(DefaultNumber.Thirteen, input);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Resubmits a certificate of the signed-in user's request that was returned for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Correct And Resubmit action of the member's Certificate Requests page.
        /// Request Flow: ICertificateRequestService.ResubmitItemAsync() -> ICertificateRequestRepository.ResubmitItemAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the requester, only while Returned For Correction; the purpose and remarks of the request are corrected, the item goes back to
        /// Pending and the issuing parish is notified.
        /// Repository Interaction: Runs StoredProcedure.CertificateRequestManage with ActionId DefaultNumber.Fourteen (resubmit) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The certificate, the purpose and the remarks.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateRequestSaveResult> ResubmitItemAsync(CertificateResubmitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Fourteen);
            parameters.Add(Params.Common.Id, input.ItemId, DbType.Int32);
            parameters.Add(Params.CertificateRequest.Purpose, input.Purpose.Trim(), DbType.String, size: CertificateRequestLimits.PurposeMaxLength);
            parameters.Add(Params.CertificateRequest.Remarks, string.IsNullOrWhiteSpace(input.Remarks) ? null : input.Remarks.Trim(), DbType.String, size: CertificateRequestLimits.RemarksMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateRequestSaveResult>(StoredProcedure.CertificateRequestManage, parameters, CommandType.StoredProcedure);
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
        /// Starts the parameter set of a list: the action, the status filter, the paging, search and sort.
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <param name="query">The query.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewListParameters(DefaultNumber action, CertificateRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(action);
            parameters.Add(Params.CertificateRequest.Status, query.Status is null ? null : (byte)query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of a decision: the action, the item and the trimmed note (null when empty).
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <param name="input">The certificate and the note.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewNoteParameters(DefaultNumber action, CertificateItemDecisionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(action);
            parameters.Add(Params.Common.Id, input.ItemId, DbType.Int32);
            parameters.Add(Params.CertificateRequest.Note, string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DbType.String, size: CertificateRequestLimits.NoteMaxLength);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the certificates of a new request (the table type Parish.CertificateItemType; each kind and entry once).
        /// </summary>
        /// <param name="items">The certificates.</param>
        /// <returns>The table to pass as StoredProcedure.CertificateItemType.</returns>
        public static DataTable ToItemTable(IEnumerable<CertificateRequestItemDTO> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            var table = new DataTable();
            table.Columns.Add(nameof(CertificateRequestItemDTO.Kind), typeof(byte));
            table.Columns.Add(nameof(CertificateRequestItemDTO.EntryId), typeof(int));
            foreach (var item in items.DistinctBy(item => (item.Kind, item.EntryId)))
            {
                table.Rows.Add((byte)item.Kind, item.EntryId);
            }

            return table;
        }

        #endregion Helpers
    }
}
