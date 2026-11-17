namespace CatholicConnect.Donor.Infrastructure.Repositories.Commitment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICommitmentRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs the donor actions of Donor.usp_Commitment_Manage through IDapperHandler with the names of Params. Every call passes @UserId =
    ///   UserContextData.UserId (the donor); no donor, organisation or creator comes from the body or the query (legacy defect 1).
    /// - Sends the pledge lines as the table type Donor.PledgeLineList, each line with its own item id and a typed date (legacy defect 12).
    /// - Every read goes through QueryMultipleAsync (the Dapper cache note of the Donor backend notes, section 8).
    /// </summary>
    public class CommitmentRepository(IDapperHandler dapperHandler, UserContextData userContext): ICommitmentRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's open item pledges and unpaid money pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: My Commitments (legacy get-commitment-details with the donor id from the query string).
        /// Request Flow: CommitmentService.GetMineAsync() -> CommitmentRepository.GetMineAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; CommitmentQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, paging and sort.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommitmentResult.
        /// </remarks>
        /// <param name="query">Paging and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<CommitmentResult>> GetMineAsync(CommitmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Five);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommitmentManage, parameters, async grid => new PagedResult<CommitmentResult> { Items = [.. await grid.ReadAsync<CommitmentResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the fund-raising, not-deleted events of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of the pledge page.
        /// Request Flow: CommitmentService.GetEventPickerAsync() -> CommitmentRepository.GetEventPickerAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The events.
        /// </remarks>
        /// <returns>The events.</returns>
        public async Task<List<CommitmentEventResult>> GetEventPickerAsync()
        {
            var events = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommitmentManage, Scoped(DefaultNumber.Two), async grid => (List<CommitmentEventResult>)[.. await grid.ReadAsync<CommitmentEventResult>()], CommandType.StoredProcedure);
            return events;
        }

        /// <summary>
        /// Returns the pledge form of one event of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The in-kind panel of the legacy Make Donation page (GetDetailsforDonation, with the donor and organisation from the browser).
        /// Request Flow: CommitmentService.GetPledgeFormAsync() -> CommitmentRepository.GetPledgeFormAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller and the event; result set 1 tells whether the event is one the caller can pledge to.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form, or null.
        /// </remarks>
        /// <param name="eventId">The event.</param>
        /// <returns>The form, or null.</returns>
        public async Task<PledgeFormResult?> GetPledgeFormAsync(int eventId)
        {
            var parameters = Scoped(DefaultNumber.Four);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommitmentManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                var header = await grid.ReadFirstOrDefaultAsync<PledgeFormEventResult>();
                List<PledgeFormItemResult> items = [.. await grid.ReadAsync<PledgeFormItemResult>()];
                List<PledgeFormGroupResult> groups = [.. await grid.ReadAsync<PledgeFormGroupResult>()];
                return found && header is not null ? new PledgeFormResult { Event = header, Items = items, Groups = groups } : null;
            }, CommandType.StoredProcedure);
            return form;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the caller's pledges of one event in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Commitment (legacy save-committment: CSV lists, the donor id from the browser, dates in the server language).
        /// Request Flow: CommitmentService.SavePledgesAsync() -> CommitmentRepository.SavePledgesAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; PledgeSaveDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the event, the donor type, the group (a group pledge only) and the lines as a table type; the date of a
        /// line with quantity 0 is not sent.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, EventId, SavedCount, RemovedCount).
        /// </remarks>
        /// <param name="input">The event, the donor type, the group and the lines.</param>
        /// <returns>The outcome.</returns>
        public async Task<CommitmentSaveResult> SavePledgesAsync(PledgeSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.One);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, input.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, input.DonorTypeId == DonationLimits.DonorTypeGroup ? input.GroupId : null, DbType.Int32);
            parameters.Add(Params.Commitment.PledgeLines, BuildLines(input.Lines).AsTableValuedParameter(StoredProcedure.PledgeLineListType));
            var outcome = await dapperHandler.QuerySingleAsync<CommitmentSaveResult>(StoredProcedure.CommitmentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the caller's own pledges.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Commitments (legacy Delete-commitment-details, a GET; the item delete had no donor check and the money delete was a
        /// hard delete, defects 1, 2 and 13).
        /// Request Flow: CommitmentService.DeleteMineAsync() -> CommitmentRepository.DeleteMineAsync() -> Donor.usp_Commitment_Manage.
        /// Validation Details: None; CommitmentDeleteDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the one pledge named.
        /// Repository Interaction: Donor.usp_Commitment_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, CommitmentId, DonationId).
        /// </remarks>
        /// <param name="input">The item pledge or the money pledge.</param>
        /// <returns>The outcome.</returns>
        public async Task<CommitmentDeleteResult> DeleteMineAsync(CommitmentDeleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Three);
            parameters.Add(Params.Commitment.CommitmentId, input.CommitmentId, DbType.Int32);
            parameters.Add(Params.Commitment.DonationId, input.CommitmentId.HasValue ? null : input.DonationId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CommitmentDeleteResult>(StoredProcedure.CommitmentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// The parameters every call starts with: the action and the caller (the token's user).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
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
        /// Builds the rows of the table type Donor.PledgeLineList (ItemId, Quantity, CommittedOn), one per line with its own item id; a line with
        /// quantity 0 carries no date.
        /// </summary>
        /// <param name="lines">The lines.</param>
        /// <returns>The table.</returns>
        private static DataTable BuildLines(List<PledgeLineDTO> lines)
        {
            var rows = new DataTable();
            rows.Columns.Add(nameof(PledgeLineDTO.ItemId), typeof(int));
            rows.Columns.Add(nameof(PledgeLineDTO.Quantity), typeof(int));
            rows.Columns.Add(nameof(PledgeLineDTO.CommittedOn), typeof(DateTime));
            foreach (var line in lines)
            {
                rows.Rows.Add(line.ItemId, line.Quantity, line.Quantity > 0 && line.CommittedOn.HasValue ? line.CommittedOn.Value.Date : DBNull.Value);
            }

            return rows;
        }

        #endregion Helpers
    }
}
