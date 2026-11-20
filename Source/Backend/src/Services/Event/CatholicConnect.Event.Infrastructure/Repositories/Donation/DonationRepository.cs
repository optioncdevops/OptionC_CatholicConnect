namespace CatholicConnect.Event.Infrastructure.Repositories.Donation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonationRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Donation_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer. The tables are the
    ///   Event service's own (decision P8-1): no Donor table is read or written.
    /// </summary>
    public class DonationRepository(IDapperHandler dapperHandler, UserContextData userContext): IDonationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the donations of an event with the header and the total amount.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donations page.
        /// Request Flow: IDonationService.GetDonationListAsync() -> DonationRepository.GetDonationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the count are read in one round trip; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.DonationManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<DonationPage?> GetDonationListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<DonationPage>();
                var items = await grid.ReadAsync<DonationResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            var funds = page is null ? null : await dapperHandler.QueryFirstOrDefaultAsync<EventFundsResult>(QueryText.EventFunds, new { query.EventId }, CommandType.Text);
            page?.SponsorshipAmount = funds?.SponsorshipAmount ?? 0;
            page?.FundsRaised = (funds?.DonationAmount ?? 0) + (funds?.SponsorshipAmount ?? 0);
            page?.TargetAmount = funds?.TargetAmount;
            return page;
        }

        /// <summary>
        /// Reads one donation with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms.
        /// Request Flow: IDonationService.GetDonationByIdAsync() -> DonationRepository.GetDonationByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Maps the header, the donation (null for id 0 or a donation of another event) and the payment types; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.DonationManage with ActionId DefaultNumber.Four (by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationFormResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier, or 0 for the blank form.</param>
        /// <returns>The form, or null when the event is not of the parish.</returns>
        public async Task<DonationFormResult?> GetDonationByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<DonationFormResult>();
                var donation = await grid.ReadFirstOrDefaultAsync<DonationResult>();
                var paymentTypes = await grid.ReadAsync<EventLookupResult>();
                header?.Donation = donation;
                header?.PaymentTypes = [.. paymentTypes];
                return header;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads one page of the pledges visitors made to an event, with the header and the pledged total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab of the Donations page.
        /// Request Flow: DonationService -> DonationRepository.GetPledgeListAsync() -> Event.usp_DonationPledge_Manage.
        /// Validation Details: None; EventContentQueryDTOValidator ran before the action.
        /// Business Logic: Passes the signed-in user's parish, so an event of another parish has no header.
        /// Repository Interaction: Event.usp_DonationPledge_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null.</returns>
        public async Task<PledgePage?> GetPledgeListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationPledgeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<PledgePage>();
                var items = await grid.ReadAsync<PledgeResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IDonationService.AddDonationAsync() -> DonationRepository.AddDonationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date was validated as yyyy-MM-dd.
        /// Business Logic: The procedure checks the event, the Completed lock, the Donation switch, the payment type and that the date is not in the future; the creator is
        /// the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.DonationManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddDonationAsync(int eventId, DonationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: DonationLimits.NameMaxLength);
            parameters.Add(Params.Donation.PaymentTypeId, input.PaymentTypeId, DbType.Int32);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: DonationLimits.AmountScale);
            parameters.Add(Params.Donation.DonationDate, ConversionHelper.ToDateOnlyNull(input.DonationDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.DonationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IDonationService.UpdateDonationAsync() -> DonationRepository.UpdateDonationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date was validated as yyyy-MM-dd.
        /// Business Logic: As the insert; the updater is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.DonationManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateDonationAsync(int eventId, int id, DonationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: DonationLimits.NameMaxLength);
            parameters.Add(Params.Donation.PaymentTypeId, input.PaymentTypeId, DbType.Int32);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: DonationLimits.AmountScale);
            parameters.Add(Params.Donation.DonationDate, ConversionHelper.ToDateOnlyNull(input.DonationDate, EventLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.DonationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a donation.
        /// Request Flow: IDonationService.DeleteDonationAsync() -> DonationRepository.DeleteDonationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Hard delete after the event, Completed lock and switch checks.
        /// Repository Interaction: Runs StoredProcedure.DonationManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteDonationAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.DonationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deletes a pledge.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of the Pledges tab.
        /// Request Flow: DonationService -> DonationRepository.DeletePledgeAsync() -> Event.usp_DonationPledge_Manage.
        /// Validation Details: None; the ids are checked by the procedure against the signed-in user's parish.
        /// Business Logic: Hard delete after the event, Completed and switch checks.
        /// Repository Interaction: Event.usp_DonationPledge_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The pledge identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeletePledgeAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.DonationPledgeManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
