namespace CatholicConnect.Event.Infrastructure.Repositories.Sponsor
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISponsorRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Sponsor_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SponsorRepository(IDapperHandler dapperHandler, UserContextData userContext): ISponsorRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the sponsors of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sponsors page.
        /// Request Flow: ISponsorService.GetSponsorListAsync() -> SponsorRepository.GetSponsorListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the total count are read in one round trip; no header row (an event of
        /// another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An EventContentPage of SponsorResult, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<EventContentPage<SponsorResult>?> GetSponsorListAsync(EventContentQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SponsorManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventContentPage<SponsorResult>>();
                var items = await grid.ReadAsync<SponsorResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISponsorService.GetSponsorByIdAsync() -> SponsorRepository.GetSponsorByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A sponsor of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The sponsor, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The sponsor, or null.</returns>
        public async Task<SponsorResult?> GetSponsorByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SponsorResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the file name of the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo through GetSponsorLogo.
        /// Request Flow: ISponsorService.GetSponsorLogoAsync() -> SponsorRepository.GetSponsorLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A logo of another event or parish, or none, is not found.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Seven (get logo file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> GetSponsorLogoFileNameAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reads the Sponsorship Type list of the organisation of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The type dropdown of the sponsor form.
        /// Request Flow: ISponsorService.GetSponsorshipTypesAsync() -> SponsorRepository.GetSponsorshipTypesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish is the signed-in user's (UserContextData), never a value of the request.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryAsync.
        /// Response Details: The rows (Id, Name), by name.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The sponsorship types.</returns>
        public async Task<List<EventLookupResult>> GetSponsorshipTypesAsync(int eventId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<EventLookupResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a sponsor to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISponsorService.AddSponsorAsync() -> SponsorRepository.AddSponsorAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure trims the name, keeps only the fields of the donation type and applies the rules.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<ContentSaveResult> AddSponsorAsync(int eventId, SponsorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SponsorLimits.NameMaxLength);
            parameters.Add(Params.Sponsor.SponsorshipType, input.SponsorshipType, DbType.Int32);
            parameters.Add(Params.Sponsor.DonationType, input.DonationType, DbType.Byte);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal);
            parameters.Add(Params.Sponsor.ItemName, input.ItemName, DbType.String, size: SponsorLimits.ItemNameMaxLength);
            parameters.Add(Params.Sponsor.ItemCount, input.ItemCount, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a sponsor of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISponsorService.UpdateSponsorAsync() -> SponsorRepository.UpdateSponsorAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure trims the name, keeps only the fields of the donation type and applies the rules.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The sponsor.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<ContentSaveResult> UpdateSponsorAsync(int eventId, int id, SponsorDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: SponsorLimits.NameMaxLength);
            parameters.Add(Params.Sponsor.SponsorshipType, input.SponsorshipType, DbType.Int32);
            parameters.Add(Params.Sponsor.DonationType, input.DonationType, DbType.Byte);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal);
            parameters.Add(Params.Sponsor.ItemName, input.ItemName, DbType.String, size: SponsorLimits.ItemNameMaxLength);
            parameters.Add(Params.Sponsor.ItemCount, input.ItemCount, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets or removes the logo of a sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded logo before its file is saved, restore the previous one when the save failed, or remove the logo.
        /// Request Flow: ISponsorService.UploadSponsorLogoAsync() / DeleteSponsorLogoAsync() -> SponsorRepository.SetSponsorLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch and the sponsor, and returns the previous file name.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Six (set logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to remove the logo.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetSponsorLogoAsync(int eventId, int id, string? fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: EventLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a sponsor of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a sponsor card.
        /// Request Flow: ISponsorService.DeleteSponsorAsync() -> SponsorRepository.DeleteSponsorAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the row deleted.
        /// Repository Interaction: Runs StoredProcedure.SponsorManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<ContentSaveResult> DeleteSponsorAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SponsorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
