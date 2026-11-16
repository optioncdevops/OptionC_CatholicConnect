namespace CatholicConnect.Donor.Infrastructure.Repositories.Donation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonationRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Donation_Manage through IDapperHandler with the names of Params. Every call passes @OrgId = UserContextData.OrganizationId
    ///   and @UserId = UserContextData.UserId; every read is bounded by the organisation and a cheque changes only when it is the organisation's.
    /// - Every read goes through QueryMultipleAsync (the Dapper cache note of the Donor backend notes, section 8).
    /// </summary>
    public class DonationRepository(IDapperHandler dapperHandler, UserContextData userContext): IDonationRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the paid online donations summed per donor (or group and member) and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Online Cash tab (legacy GetDonationDetails FilterId 1).
        /// Request Flow: DonationService.GetOnlineAsync() -> DonationRepository.GetOnlineAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; DonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging, sort and the filters.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of OnlineDonationResult.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<OnlineDonationResult>> GetOnlineAsync(DonationQueryDTO query)
        {
            return ReadListAsync<OnlineDonationResult>(DefaultNumber.Two, query);
        }

        /// <summary>
        /// Returns the paid online donations of one row of the online list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donation History dialog (legacy get-online-donation-history).
        /// Request Flow: DonationService.GetOnlineHistoryAsync() -> DonationRepository.GetOnlineHistoryAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; DonationHistoryQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the row and the date filter.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The donations, oldest first.
        /// </remarks>
        /// <param name="query">The row and the date filter.</param>
        /// <returns>The donations.</returns>
        public async Task<List<OnlineHistoryItemResult>> GetOnlineHistoryAsync(DonationHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Three);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, query.DonorTypeId == DonationLimits.DonorTypeGroup ? query.GroupId : null, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            var rows = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationManage, parameters, async grid => (List<OnlineHistoryItemResult>)[.. await grid.ReadAsync<OnlineHistoryItemResult>()], CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Returns one page of the in-hand cash donations, gift lines and approved cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Hand Cash / Gifts tab (legacy GetDonationDetails FilterId 2).
        /// Request Flow: DonationService.GetInHandAsync() -> DonationRepository.GetInHandAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; DonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging, sort and the filters.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of InHandDonationResult.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<InHandDonationResult>> GetInHandAsync(DonationQueryDTO query)
        {
            return ReadListAsync<InHandDonationResult>(DefaultNumber.Four, query);
        }

        /// <summary>
        /// Returns one page of the cheques of any status.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checks Cleared tab (legacy GetDonationDetails FilterId 3).
        /// Request Flow: DonationService.GetChequesAsync() -> DonationRepository.GetChequesAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; DonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging, sort and the filters.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of ChequeResult.
        /// </remarks>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<ChequeResult>> GetChequesAsync(DonationQueryDTO query)
        {
            return ReadListAsync<ChequeResult>(DefaultNumber.Five, query);
        }

        /// <summary>
        /// Returns the donor block and one page of the donations of a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The single donor donations view (legacy get-individual-donor-donation-details, which had no membership check).
        /// Request Flow: DonationService.GetDonorDonationsAsync() -> DonationRepository.GetDonorDonationsAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; DonorDonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the donor and paging; result set 1 tells whether the donor is a member.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The view, or null when the donor is not a member of the organisation.
        /// </remarks>
        /// <param name="query">The donor and paging.</param>
        /// <returns>The view, or null.</returns>
        public async Task<DonorDonationsResult?> GetDonorDonationsAsync(DonorDonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Six);
            AddPaging(parameters, query);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            var view = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                var donor = await grid.ReadFirstOrDefaultAsync<DonationDonorResult>();
                List<DonationRowResult> items = [.. await grid.ReadAsync<DonationRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return found && donor is not null
                    ? new DonorDonationsResult { Donor = donor, Donations = new DonationPagedResult<DonationRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = query.PageNumber, PageSize = query.PageSize } }
                    : null;
            }, CommandType.StoredProcedure);
            return view;
        }

        /// <summary>
        /// Returns one page of the donations made for a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group donations dialog (legacy get-group-donations, which had no organisation check).
        /// Request Flow: DonationService.GetGroupDonationsAsync() -> DonationRepository.GetGroupDonationsAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; GroupDonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the group and paging; result set 1 tells whether the group is the organisation's.
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 7 (DefaultNumber.Seven) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, or null when the group is not found.
        /// </remarks>
        /// <param name="query">The group and paging.</param>
        /// <returns>The page, or null.</returns>
        public async Task<DonationPagedResult<DonationRowResult>?> GetGroupDonationsAsync(GroupDonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Seven);
            AddPaging(parameters, query);
            parameters.Add(Params.Common.GroupId, query.GroupId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                List<DonationRowResult> items = [.. await grid.ReadAsync<DonationRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return found
                    ? new DonationPagedResult<DonationRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = query.PageNumber, PageSize = query.PageSize }
                    : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a Submitted cheque of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve / reject of the Checks Cleared tab (legacy update-check-payment, a GET with no rule).
        /// Request Flow: DonationService.SetChequeStatusAsync() -> DonationRepository.SetChequeStatusAsync() -> Donor.usp_Donation_Manage.
        /// Validation Details: None; ChequeStatusDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the cheque, the decision and the trimmed reason (a reject only).
        /// Repository Interaction: Donor.usp_Donation_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, ChequeId).
        /// </remarks>
        /// <param name="input">The cheque, the decision and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<ChequeStatusSaveResult> SetChequeStatusAsync(ChequeStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.One);
            parameters.Add(Params.Donation.ChequeId, input.ChequeId, DbType.Int32);
            parameters.Add(Params.Donation.Approve, input.Approve, DbType.Boolean);
            parameters.Add(Params.Donation.Reason, input.Approve ? null : input.Reason?.Trim(), DbType.AnsiString, size: DonationLimits.ReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ChequeStatusSaveResult>(StoredProcedure.DonationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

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
        /// Adds the page, the page size and the sort of a list (the search of the query is not used by the donation lists).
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
        /// Reads one page of a filtered donation list (ActionId 2, 4 or 5): the rows, then the total count and amount.
        /// </summary>
        /// <typeparam name="T">The row type.</typeparam>
        /// <param name="action">The ActionId.</param>
        /// <param name="query">Paging and filters.</param>
        /// <returns>The page.</returns>
        private async Task<DonationPagedResult<T>> ReadListAsync<T>(DefaultNumber action, DonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(action);
            AddPaging(parameters, query);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Donation.DonatedBy, query.DonatedBy, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Donation.EventStatusId, query.EventStatusId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationManage, parameters, async grid =>
            {
                List<T> items = [.. await grid.ReadAsync<T>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return new DonationPagedResult<T> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion Helpers
    }
}
