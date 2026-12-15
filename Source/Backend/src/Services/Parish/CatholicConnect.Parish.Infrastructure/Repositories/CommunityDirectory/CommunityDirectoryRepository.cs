namespace CatholicConnect.Parish.Infrastructure.Repositories.CommunityDirectory
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICommunityDirectoryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_CommunityDirectory_Get (actions 1 to 10) through IDapperHandler, read only, and Parish.usp_FamilyDirectoryListing_Manage (the
    ///   signed-in user's household listing, script 866) and Parish.usp_DirectoryContact_Manage ("Who to contact for...", script 868), for the parish of UserContextData; only Result DTOs leave this layer.
    /// - Sends the signed-in user too where the rows carry MessageUserId (staff, clergy, council members, school staff; script 865), so no one is offered a message to themselves.
    /// </summary>
    public class CommunityDirectoryRepository(IDapperHandler dapperHandler, UserContextData userContext): ICommunityDirectoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the directory of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the count tiles of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetSummaryAsync() -> ICommunityDirectoryRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Live rows only; the parish is UserContextData.ParishId (the token's).
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.One (summary) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The counts, or null when the procedure returns no row.
        /// </remarks>
        ///         /// <returns>The counts.</returns>
        public async Task<CommunityDirectorySummaryResult?> GetSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var summary = await dapperHandler.QueryFirstOrDefaultAsync<CommunityDirectorySummaryResult>(StoredProcedure.CommunityDirectoryGet, parameters, CommandType.StoredProcedure);
            return summary;
        }

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Families list of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetFamilyListAsync() -> ICommunityDirectoryRepository.GetFamilyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Two (families) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryFamilyResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectoryFamilyResult>> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CommunityDirectory.Letter, query.Letter, DbType.String);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectoryFamilyResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectoryFamilyResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the staff of the signed-in user's parish who are not archived.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff list of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetStaffListAsync() -> ICommunityDirectoryRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Three (staff) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryStaffResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectoryStaffResult>> GetStaffListAsync(CommunityDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectoryStaffResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectoryStaffResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the associations, councils or communities of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations, Councils and Communities lists of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetMinistryListAsync() -> ICommunityDirectoryRepository.GetMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the token's parish, the kind, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Four (ministries) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectoryMinistryResult.
        /// </remarks>
        /// <param name="query">The ministry kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectoryMinistryResult>> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CommunityDirectory.Kind, (byte)query.Kind, DbType.Byte);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectoryMinistryResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectoryMinistryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the Parish tab: the parish, its clergy and its recurring Mass times.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish tab of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.GetParishAsync() -> ICommunityDirectoryRepository.GetParishAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; three result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parish (null when not found), the clergy and the Mass times.
        /// </remarks>
        /// <returns>The Parish tab.</returns>
        public async Task<CommunityDirectoryParishResult> GetParishAsync()
        {
            var parameters = Scope(DefaultNumber.Five);
            var parish = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new CommunityDirectoryParishResult
            {
                Parish = await grid.ReadFirstOrDefaultAsync<CommunityDirectoryParishInfoResult>(),
                Clergy = [.. await grid.ReadAsync<CommunityDirectoryPersonResult>()],
                MassTimes = [.. await grid.ReadAsync<CommunityDirectoryMassTimeResult>()]
            }, CommandType.StoredProcedure);
            return parish;
        }

        /// <summary>
        /// Reads the active councils of the parish with their active members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Council tab.
        /// Request Flow: ICommunityDirectoryService.GetCouncilsAsync() -> ICommunityDirectoryRepository.GetCouncilsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; the councils, then their members, put under their council.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The councils in name order, each with its members in role order.
        /// </remarks>
        /// <returns>The councils.</returns>
        public async Task<List<CommunityDirectoryCouncilResult>> GetCouncilsAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var councils = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid =>
            {
                List<CommunityDirectoryCouncilResult> rows = [.. await grid.ReadAsync<CommunityDirectoryCouncilResult>()];
                var members = (await grid.ReadAsync<CommunityDirectoryCouncilMemberResult>()).ToLookup(member => member.CouncilId);
                rows.ForEach(council => council.Members = [.. members[council.Id]]);
                return rows;
            }, CommandType.StoredProcedure);
            return councils;
        }

        /// <summary>
        /// Reads the next and the last council meetings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Meetings card of the Parish Council tab.
        /// Request Flow: ICommunityDirectoryService.GetMeetingsAsync() -> ICommunityDirectoryRepository.GetMeetingsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; at most six upcoming and six past meetings.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The upcoming meetings first, then the past ones.
        /// </remarks>
        /// <returns>The meetings.</returns>
        public async Task<List<CommunityDirectoryMeetingResult>> GetMeetingsAsync()
        {
            var parameters = Scope(DefaultNumber.Seven);
            var meetings = await dapperHandler.QueryAsync<CommunityDirectoryMeetingResult>(StoredProcedure.CommunityDirectoryGet, parameters, CommandType.StoredProcedure);
            return [.. meetings];
        }

        /// <summary>
        /// Reads the active schools of the parish with their active staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the School tab.
        /// Request Flow: ICommunityDirectoryService.GetSchoolsAsync() -> ICommunityDirectoryRepository.GetSchoolsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; elementary and high schools located in, sponsored by or linked to the parish, then their staff, put under their school.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The schools in name order, each with its staff.
        /// </remarks>
        /// <returns>The schools.</returns>
        public async Task<List<CommunityDirectorySchoolResult>> GetSchoolsAsync()
        {
            var parameters = Scope(DefaultNumber.Eight);
            var schools = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid =>
            {
                List<CommunityDirectorySchoolResult> rows = [.. await grid.ReadAsync<CommunityDirectorySchoolResult>()];
                var staff = (await grid.ReadAsync<CommunityDirectorySchoolStaffResult>()).ToLookup(person => person.InstitutionId);
                rows.ForEach(school => school.Staff = [.. staff[school.Id]]);
                return rows;
            }, CommandType.StoredProcedure);
            return schools;
        }

        /// <summary>
        /// Searches the families, staff, associations, councils and communities of the parish by name.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the results of the search box of the Community Directory page.
        /// Request Flow: ICommunityDirectoryService.SearchAsync() -> ICommunityDirectoryRepository.SearchAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; a blank search finds nothing; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CommunityDirectorySearchResult.
        /// </remarks>
        /// <param name="query">The search text and the paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CommunityDirectorySearchResult>> SearchAsync(CommunityDirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CommunityDirectoryGet, parameters, async grid => new PagedResult<CommunityDirectorySearchResult>
            {
                Items = [.. await grid.ReadAsync<CommunityDirectorySearchResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the first letters of the family names of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable the A to Z buttons of the Members tab that have families.
        /// Request Flow: ICommunityDirectoryService.GetLettersAsync() -> ICommunityDirectoryRepository.GetLettersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO, when there is one, was validated before the action ran.
        /// Business Logic: The token's parish; upper-case letters A to Z in order.
        /// Repository Interaction: Runs StoredProcedure.CommunityDirectoryGet with ActionId DefaultNumber.Ten through IDapperHandler.QueryAsync.
        /// Response Details: The letters.
        /// </remarks>
        /// <returns>The letters.</returns>
        public async Task<List<string>> GetLettersAsync()
        {
            var parameters = Scope(DefaultNumber.Ten);
            var letters = await dapperHandler.QueryAsync<string>(StoredProcedure.CommunityDirectoryGet, parameters, CommandType.StoredProcedure);
            return [.. letters];
        }

        /// <summary>
        /// Reads the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Listing card of the Members tab.
        /// Request Flow: ICommunityDirectoryService.GetMyListingAsync() -> ICommunityDirectoryRepository.GetMyListingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The family of the token's user in the token's parish (script 866); the defaults when the household never saved its choices.
        /// Repository Interaction: Runs StoredProcedure.FamilyDirectoryListingManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The choices, or null when the user belongs to no family of the parish.
        /// </remarks>
        /// <returns>The choices or null.</returns>
        public async Task<CommunityDirectoryListingResult?> GetMyListingAsync()
        {
            var parameters = Scope(DefaultNumber.One);
            var listing = await dapperHandler.QueryFirstOrDefaultAsync<CommunityDirectoryListingResult>(StoredProcedure.FamilyDirectoryListingManage, parameters, CommandType.StoredProcedure);
            return listing;
        }

        /// <summary>
        /// Reads the "Who to contact for..." list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the "Who To Contact For" card of the Parish tab and the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.GetContactListAsync() -> ICommunityDirectoryRepository.GetContactListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The token's parish, at most 50 rows by order and topic; the signed-in user is never offered a message to themselves.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Five through IDapperHandler.QueryAsync.
        /// Response Details: The rows, possibly none.
        /// </remarks>
        /// <returns>The rows.</returns>
        public async Task<List<DirectoryContactListResult>> GetContactListAsync()
        {
            var parameters = Scope(DefaultNumber.Five);
            var contacts = await dapperHandler.QueryAsync<DirectoryContactListResult>(StoredProcedure.DirectoryContactManage, parameters, CommandType.StoredProcedure);
            return [.. contacts];
        }

        /// <summary>
        /// Reads one "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a topic.
        /// Request Flow: ICommunityDirectoryService.GetContactByIdAsync() -> ICommunityDirectoryRepository.GetContactByIdAsync() -> SQL Server.
        /// Validation Details: None; the key was validated before the action ran.
        /// Business Logic: A row of another parish or a deleted row is not found.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The row, or null.
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The row or null.</returns>
        public async Task<DirectoryContactResult?> GetContactByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var contact = await dapperHandler.QueryFirstOrDefaultAsync<DirectoryContactResult>(StoredProcedure.DirectoryContactManage, parameters, CommandType.StoredProcedure);
            return contact;
        }

        /// <summary>
        /// Reads the people a topic may write to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message To select of the topic form.
        /// Request Flow: ICommunityDirectoryService.GetContactOptionListAsync() -> ICommunityDirectoryRepository.GetContactOptionListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish priest, the clergy and the staff of the token's parish with an active sign-in, by name.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The people, possibly none.
        /// </remarks>
        /// <returns>The people.</returns>
        public async Task<List<DirectoryContactOptionResult>> GetContactOptionListAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var options = await dapperHandler.QueryAsync<DirectoryContactOptionResult>(StoredProcedure.DirectoryContactManage, parameters, CommandType.StoredProcedure);
            return [.. options];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a "Who to contact for..." topic to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a new topic of the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.AddContactAsync() -> ICommunityDirectoryRepository.AddContactAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: One topic once per parish, at most 50 rows, the message person a priest or staff member of the parish who signs in (all checked by the procedure).
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new id, or -1, -2, -3.
        /// </remarks>
        /// <param name="input">The topic.</param>
        /// <returns>The procedure's result code.</returns>
        public async Task<int> AddContactAsync(DirectoryContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = ContactParameters(DefaultNumber.One, input);
            var outcome = await dapperHandler.QuerySingleAsync<DirectoryContactSaveResult>(StoredProcedure.DirectoryContactManage, parameters, CommandType.StoredProcedure);
            return outcome.Result;
        }

        /// <summary>
        /// Tells a ministry or group of the signed-in user's parish that the user is interested ("I'm Interested", script 880).
        /// </summary>
        /// <remarks>
        /// Purpose: Send the interest of the Ministries and Groups tabs of the Community Directory.
        /// Request Flow: ICommunityDirectoryService.ExpressInterestAsync() -> ICommunityDirectoryRepository.ExpressInterestAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The parish and the person are the token's (Scope); the procedure checks the ministry, a member of it and a second send, then writes the
        /// interest and the portal message to the leader (or the parish office) in one transaction. A blank note is sent as null.
        /// Repository Interaction: Runs StoredProcedure.MinistryInterestManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new id, or 0 (no such ministry), -1 (already told), -2 (already serving).
        /// </remarks>
        /// <param name="input">The ministry and the optional note.</param>
        /// <returns>The procedure's result code.</returns>
        public async Task<int> ExpressInterestAsync(MinistryInterestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.CommunityDirectory.Kind, (byte)input.Kind, DbType.Byte);
            parameters.Add(Params.CommunityDirectory.MinistryId, input.MinistryId, DbType.Int32);
            parameters.Add(Params.CommunityDirectory.Note, ConversionHelper.LimitText(input.Note, CommunityDirectoryLimits.InterestNoteMaxLength), DbType.String, size: CommunityDirectoryLimits.InterestNoteMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<MinistryInterestSaveResult>(StoredProcedure.MinistryInterestManage, parameters, CommandType.StoredProcedure);
            return outcome.Result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the switches of the My Listing card.
        /// Request Flow: ICommunityDirectoryService.SaveMyListingAsync() -> ICommunityDirectoryRepository.SaveMyListingAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The family of the token's user in the token's parish (script 866); inserted or updated in one locked transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyDirectoryListingManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 saved, 0 the user belongs to no family of the parish.
        /// </remarks>
        /// <param name="input">The seven switches.</param>
        /// <returns>The procedure's result code.</returns>
        public async Task<int> SaveMyListingAsync(CommunityDirectoryListingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.CommunityDirectory.IsListed, input.IsListed, DbType.Boolean);
            parameters.Add(Params.CommunityDirectory.ShowChildren, input.ShowChildren, DbType.Boolean);
            parameters.Add(Params.CommunityDirectory.ShowPhone, input.ShowPhone, DbType.Boolean);
            parameters.Add(Params.CommunityDirectory.ShowEmail, input.ShowEmail, DbType.Boolean);
            parameters.Add(Params.CommunityDirectory.ShowAddress, input.ShowAddress, DbType.Boolean);
            parameters.Add(Params.CommunityDirectory.ShowMinistries, input.ShowMinistries, DbType.Boolean);
            parameters.Add(Params.CommunityDirectory.AllowMessages, input.AllowMessages, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<CommunityDirectoryListingSaveResult>(StoredProcedure.FamilyDirectoryListingManage, parameters, CommandType.StoredProcedure);
            return outcome.Result;
        }

        /// <summary>
        /// Updates a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an edited topic of the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.UpdateContactAsync() -> ICommunityDirectoryRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The row must belong to the token's parish; the topic stays unique; the message person as on an add.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, 0 not found, -1, -3.
        /// </remarks>
        /// <param name="input">The topic and its row.</param>
        /// <returns>The procedure's result code.</returns>
        public async Task<int> UpdateContactAsync(DirectoryContactUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = ContactParameters(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DirectoryContactSaveResult>(StoredProcedure.DirectoryContactManage, parameters, CommandType.StoredProcedure);
            return outcome.Result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove a topic from the Directory Contacts page.
        /// Request Flow: ICommunityDirectoryService.DeleteContactAsync() -> ICommunityDirectoryRepository.DeleteContactAsync() -> SQL Server.
        /// Validation Details: None; the key was validated before the action ran.
        /// Business Logic: The row must belong to the token's parish.
        /// Repository Interaction: Runs StoredProcedure.DirectoryContactManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>The procedure's result code.</returns>
        public async Task<int> DeleteContactAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DirectoryContactSaveResult>(StoredProcedure.DirectoryContactManage, parameters, CommandType.StoredProcedure);
            return outcome.Result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the signed-in user (never offered as a message recipient, script 865;
        /// the owner of the household listing, script 866).
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of an add or update of a "Who to contact for..." topic: the scope of the call and the fields of the topic (blank optional
        /// texts are sent as null).
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <param name="input">The topic.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters ContactParameters(DefaultNumber action, DirectoryContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.CommunityDirectory.Topic, input.Topic.Trim(), DbType.String, size: 100);
            parameters.Add(Params.CommunityDirectory.ContactName, input.ContactName.Trim(), DbType.String, size: 150);
            parameters.Add(Params.CommunityDirectory.Phone, ConversionHelper.LimitText(input.Phone, 50), DbType.String, size: 50);
            parameters.Add(Params.Common.Email, ConversionHelper.LimitText(input.Email, 255), DbType.String, size: 255);
            parameters.Add(Params.CommunityDirectory.MessageUserId, input.MessageUserId, DbType.Int32);
            parameters.Add(Params.CommunityDirectory.SortOrder, input.SortOrder, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
