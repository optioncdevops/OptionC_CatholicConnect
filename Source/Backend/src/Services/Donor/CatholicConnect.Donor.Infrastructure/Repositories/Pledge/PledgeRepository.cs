namespace CatholicConnect.Donor.Infrastructure.Repositories.Pledge
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPledgeRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs the Admin actions of Donor.usp_Commitment_Manage through IDapperHandler with the names of Params. Every call passes @OrgId =
    ///   UserContextData.OrganizationId and @UserId = UserContextData.UserId; every read is bounded by the organisation (legacy defect 1).
    /// - Sends the received rows as the table type Donor.ReceiptLineList (legacy: parallel CSV lists and a positional insert, defects 10 and 12).
    /// - Every read goes through QueryMultipleAsync (the Dapper cache note of the Donor backend notes, section 8).
    /// </summary>
    public class PledgeRepository(IDapperHandler dapperHandler, UserContextData userContext): IPledgeRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the open item pledges and unpaid money pledges of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab (legacy get-committment: dynamic SQL, paid scheduled donations listed, one Confirm link per donor and event).
        /// Request Flow: PledgeService.GetListAsync() -> PledgeRepository.GetListAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; PledgeQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging, sort and the filters.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PledgeResult.
        /// </remarks>
        /// <param name="query">Paging, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<PledgeResult>> GetListAsync(PledgeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Six);
            AddPaging(parameters, query);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommitmentManage, parameters, async grid => new PagedResult<PledgeResult> { Items = [.. await grid.ReadAsync<PledgeResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the pledge status per item of the organisation's events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledge Status tab (legacy get-committment-status: committed over every organisation, negative sums, defect 9).
        /// Request Flow: PledgeService.GetStatusAsync() -> PledgeRepository.GetStatusAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; PledgeStatusQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging and the event filter.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 7 (DefaultNumber.Seven) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PledgeStatusResult.
        /// </remarks>
        /// <param name="query">Paging and the event filter.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<PledgeStatusResult>> GetStatusAsync(PledgeStatusQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Seven);
            AddPaging(parameters, query);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommitmentManage, parameters, async grid => new PagedResult<PledgeStatusResult> { Items = [.. await grid.ReadAsync<PledgeStatusResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the Confirm Donation page of one donor and event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm Donation page (legacy get-inkind-committment: organisation name from another database, home-row Admins only).
        /// Request Flow: PledgeService.GetConfirmationAsync() -> PledgeRepository.GetConfirmationAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; PledgeConfirmationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the donor, the event and the donor type; result set 1 tells whether there is anything to
        /// confirm.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 8 (DefaultNumber.Eight) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, or null.
        /// </remarks>
        /// <param name="query">The donor, the event and the donor type.</param>
        /// <returns>The page, or null.</returns>
        public async Task<PledgeConfirmationResult?> GetConfirmationAsync(PledgeConfirmationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Eight);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommitmentManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                var donor = await grid.ReadFirstOrDefaultAsync<ConfirmationDonorResult>();
                var header = await grid.ReadFirstOrDefaultAsync<ConfirmationEventResult>();
                List<int> imageIds = [.. await grid.ReadAsync<int>()];
                List<ConfirmationPledgeResult> pledges = [.. await grid.ReadAsync<ConfirmationPledgeResult>()];
                List<ConfirmationReceiverResult> receivers = [.. await grid.ReadAsync<ConfirmationReceiverResult>()];
                return found && donor is not null && header is not null
                    ? new PledgeConfirmationResult { Donor = donor, Event = header, ImageIds = imageIds, Pledges = pledges, Receivers = receivers }
                    : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the received quantities of open pledges in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm (legacy confirm-Inkindcommittment-admin: CSV lists, a positional insert, no transaction, a partial receipt closed the
        /// pledge; defect 10).
        /// Request Flow: PledgeService.ConfirmAsync() -> PledgeRepository.ConfirmAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; PledgeConfirmDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the event and the rows as a table type.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 9 (DefaultNumber.Nine).
        /// Response Details: The outcome row (Outcome, EventId, ReceiptCount, ClosedCount).
        /// </remarks>
        /// <param name="input">The event and the received rows.</param>
        /// <returns>The outcome.</returns>
        public async Task<PledgeConfirmSaveResult> ConfirmAsync(PledgeConfirmDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Nine);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Pledge.Receipts, BuildReceipts(input.Lines).AsTableValuedParameter(StoredProcedure.ReceiptLineListType));
            var outcome = await dapperHandler.QuerySingleAsync<PledgeConfirmSaveResult>(StoredProcedure.CommitmentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// The parameters every call starts with: the action and the scope of the token (the organisation and the user).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the page, the page size and the sort of a list (the search of the query is not used).
        /// </summary>
        /// <param name="parameters">The parameters.</param>
        /// <param name="query">The query.</param>
        private static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Builds the rows of the table type Donor.ReceiptLineList (CommitmentId, Quantity, EstimatedAmount, ReceivedBy).
        /// </summary>
        /// <param name="lines">The received rows.</param>
        /// <returns>The table.</returns>
        private static DataTable BuildReceipts(List<ReceiptLineDTO> lines)
        {
            var rows = new DataTable();
            rows.Columns.Add(nameof(ReceiptLineDTO.CommitmentId), typeof(int));
            rows.Columns.Add(nameof(ReceiptLineDTO.Quantity), typeof(int));
            rows.Columns.Add(nameof(ReceiptLineDTO.EstimatedAmount), typeof(decimal));
            rows.Columns.Add(nameof(ReceiptLineDTO.ReceivedBy), typeof(int));
            foreach (var line in lines)
            {
                rows.Rows.Add(line.CommitmentId, line.Quantity, line.EstimatedAmount, line.ReceivedBy);
            }

            return rows;
        }

        #endregion Helpers
    }
}
