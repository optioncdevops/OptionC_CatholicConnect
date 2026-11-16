namespace CatholicConnect.Event.Infrastructure.Repositories.Speaker
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISpeakerRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Speaker_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SpeakerRepository(IDapperHandler dapperHandler, UserContextData userContext): ISpeakerRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the speakers of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Speakers page.
        /// Request Flow: ISpeakerService.GetSpeakerListAsync() -> SpeakerRepository.GetSpeakerListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the header, the page and the total count are read in one round trip; no header row (an event of
        /// another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An EventContentPage of SpeakerResult, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        public async Task<EventContentPage<SpeakerResult>?> GetSpeakerListAsync(EventContentQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SpeakerManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventContentPage<SpeakerResult>>();
                var items = await grid.ReadAsync<SpeakerResult>();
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
        /// Reads one speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: ISpeakerService.GetSpeakerByIdAsync() -> SpeakerRepository.GetSpeakerByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A speaker of another event or parish, or a deleted one, is not found.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The speaker, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The speaker, or null.</returns>
        public async Task<SpeakerResult?> GetSpeakerByIdAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SpeakerResult>(StoredProcedure.SpeakerManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads one page of the active users of the parish that can be chosen as speakers.
        /// </summary>
        /// <remarks>
        /// Purpose: The existing-users picker of the speaker form.
        /// Request Flow: ISpeakerService.GetExistingUserListAsync() -> SpeakerRepository.GetExistingUserListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging and search as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Six (existing users) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SpeakerUserResult.
        /// </remarks>
        /// <param name="query">The event, paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SpeakerUserResult>> GetExistingUserListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SpeakerManage, parameters, async grid => new PagedResult<SpeakerUserResult>
            {
                Items = [.. await grid.ReadAsync<SpeakerUserResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the file name of the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo through GetSpeakerLogo.
        /// Request Flow: ISpeakerService.GetSpeakerLogoAsync() -> SpeakerRepository.GetSpeakerLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A logo of another event or parish, or none, is not found.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Eight (get logo file name) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the file name, or 0.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> GetSpeakerLogoFileNameAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SpeakerManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a speaker to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ISpeakerService.AddSpeakerAsync() -> SpeakerRepository.AddSpeakerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure trims the texts, copies the user's names and e-mail for an existing user and applies the rules.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<ContentSaveResult> AddSpeakerAsync(int eventId, SpeakerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Speaker.SpeakerUserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: SpeakerLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: SpeakerLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: SpeakerLimits.EmailMaxLength);
            parameters.Add(Params.Common.JobTitle, input.JobTitle, DbType.String, size: SpeakerLimits.JobTitleMaxLength);
            parameters.Add(Params.Speaker.Organization, input.Organization, DbType.String, size: SpeakerLimits.OrganizationMaxLength);
            parameters.Add(Params.Speaker.Profile, input.Profile, DbType.String, size: SpeakerLimits.ProfileMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SpeakerManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a speaker of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ISpeakerService.UpdateSpeakerAsync() -> SpeakerRepository.UpdateSpeakerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure trims the texts, copies the user's names and e-mail again for an existing user and applies the rules.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The speaker.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<ContentSaveResult> UpdateSpeakerAsync(int eventId, int id, SpeakerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Speaker.SpeakerUserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: SpeakerLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: SpeakerLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: SpeakerLimits.EmailMaxLength);
            parameters.Add(Params.Common.JobTitle, input.JobTitle, DbType.String, size: SpeakerLimits.JobTitleMaxLength);
            parameters.Add(Params.Speaker.Organization, input.Organization, DbType.String, size: SpeakerLimits.OrganizationMaxLength);
            parameters.Add(Params.Speaker.Profile, input.Profile, DbType.String, size: SpeakerLimits.ProfileMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SpeakerManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets or removes the logo of a speaker.
        /// </summary>
        /// <remarks>
        /// Purpose: Record an uploaded logo before its file is saved, restore the previous one when the save failed, or remove the logo.
        /// Request Flow: ISpeakerService.UploadSpeakerLogoAsync() / DeleteSpeakerLogoAsync() -> SpeakerRepository.SetSpeakerLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock, the module switch and the speaker, and returns the previous file name.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Seven (set logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the previous file name, or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null to remove the logo.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetSpeakerLogoAsync(int eventId, int id, string? fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: EventLimits.StoredFileNameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SpeakerManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a speaker of an event (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a speaker card.
        /// Request Flow: ISpeakerService.DeleteSpeakerAsync() -> SpeakerRepository.DeleteSpeakerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure checks the event, the Completed lock and the module switch, and flags the row deleted.
        /// Repository Interaction: Runs StoredProcedure.SpeakerManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or a ContentSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<ContentSaveResult> DeleteSpeakerAsync(int eventId, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.SpeakerManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
