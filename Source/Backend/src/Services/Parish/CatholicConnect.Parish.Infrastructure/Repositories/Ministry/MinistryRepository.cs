namespace CatholicConnect.Parish.Infrastructure.Repositories.Ministry
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMinistryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Ministry_Manage and Parish.usp_MinistryMember_Manage through IDapperHandler for the parish of UserContextData and the kind of the
    ///   controller; only Result DTOs leave this layer.
    /// </summary>
    public class MinistryRepository(IDapperHandler dapperHandler, UserContextData userContext): IMinistryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the ministries of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Councils, Associations or Communities grid.
        /// Request Flow: IMinistryService.GetMinistriesAsync() -> IMinistryRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the kind, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryListResult.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistryListResult>> GetListAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, kind);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryManage, parameters, async grid => new PagedResult<MinistryListResult>
            {
                Items = [.. await grid.ReadAsync<MinistryListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IMinistryService.GetMinistryAsync() -> IMinistryRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A ministry of another parish or kind is not found.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The ministry, or null.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry, or null.</returns>
        public async Task<MinistryResult?> GetByIdAsync(MinistryKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Four, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var ministry = await dapperHandler.QueryFirstOrDefaultAsync<MinistryResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return ministry;
        }

        /// <summary>
        /// Reads the lists of the member dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role and Member Type selects.
        /// Request Flow: IMinistryService.GetOptionsAsync() -> IMinistryRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The roles and the kinds of person.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <returns>The roles and the kinds of person.</returns>
        public async Task<MinistryOptionsResult> GetOptionsAsync(MinistryKind kind)
        {
            var parameters = Scope(DefaultNumber.Six, kind);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryManage, parameters, async grid => new MinistryOptionsResult
            {
                ManagementRoles = [.. await grid.ReadAsync<LookupResult>()],
                PersonTypes = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the members of one ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members card of the ministry form (server-side paging, search and sort).
        /// Request Flow: IMinistryService.GetMembersAsync() -> IMinistryRepository.GetMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A ministry of another parish or kind has no rows; by default the active members first, by role order and name; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MinistryMemberManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryMemberResult.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistryMemberResult>> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, kind);
            parameters.Add(Params.Ministry.MinistryId, query.MinistryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryMemberManage, parameters, async grid => new PagedResult<MinistryMemberResult>
            {
                Items = [.. await grid.ReadAsync<MinistryMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one member of a ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog of a member.
        /// Request Flow: IMinistryService.GetMemberAsync() -> IMinistryRepository.GetMemberByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A row of another parish's or kind's ministry is not found.
        /// Repository Interaction: Runs StoredProcedure.MinistryMemberManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The member, or null.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The member, or null.</returns>
        public async Task<MinistryMemberResult?> GetMemberByIdAsync(MinistryKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Four, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var member = await dapperHandler.QueryFirstOrDefaultAsync<MinistryMemberResult>(StoredProcedure.MinistryMemberManage, parameters, CommandType.StoredProcedure);
            return member;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ministry of a kind to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMinistryService.AddMinistryAsync() -> IMinistryRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the name for the kind in the parish.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MinistrySaveStatus.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistrySaveResult> AddAsync(MinistryKind kind, MinistryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, kind);
            AddMinistryParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MinistrySaveResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a member to a ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a member.
        /// Request Flow: IMinistryService.AddMemberAsync() -> IMinistryRepository.AddMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the ministry (of the parish, the kind, active),
        /// the person, the role, the dates, the status and the duplicate rule.
        /// Repository Interaction: Runs StoredProcedure.MinistryMemberManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MinistrySaveStatus.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistrySaveResult> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, kind);
            parameters.Add(Params.Ministry.MinistryId, input.MinistryId, DbType.Int32);
            AddMemberParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MinistrySaveResult>(StoredProcedure.MinistryMemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMinistryService.UpdateMinistryAsync() -> IMinistryRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy (the creator is kept; the legacy overwrote it).
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MinistrySaveStatus.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistrySaveResult> UpdateAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddMinistryParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MinistrySaveResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Updates a member of a ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a member.
        /// Request Flow: IMinistryService.UpdateMemberAsync() -> IMinistryRepository.UpdateMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the ministry is the row's; the row itself is excluded from the
        /// duplicate rule.
        /// Repository Interaction: Runs StoredProcedure.MinistryMemberManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MinistrySaveStatus.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistrySaveResult> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddMemberParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MinistrySaveResult>(StoredProcedure.MinistryMemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a ministry of a kind of the signed-in user's parish with its members, meetings and activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IMinistryService.DeleteMinistryAsync() -> IMinistryRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the members, meetings and activities are deleted in the same transaction (script 951).
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MinistrySaveStatus.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistrySaveResult> DeleteAsync(MinistryKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MinistrySaveResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes (soft delete) a member of a ministry of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card.
        /// Request Flow: IMinistryService.DeleteMemberAsync() -> IMinistryRepository.DeleteMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; refused while the ministry is inactive.
        /// Repository Interaction: Runs StoredProcedure.MinistryMemberManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MinistrySaveStatus.
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistrySaveResult> DeleteMemberAsync(MinistryKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MinistrySaveResult>(StoredProcedure.MinistryMemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the kind.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="kind">The kind.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, MinistryKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            return parameters;
        }

        /// <summary>
        /// Adds the columns a ministry add and update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddMinistryParameters(DynamicParameters parameters, MinistryDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: MinistryLimits.NameMaxLength);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Ministry.Vision, input.Vision, DbType.String, size: MinistryLimits.TextMaxLength);
            parameters.Add(Params.Ministry.Mission, input.Mission, DbType.String, size: MinistryLimits.TextMaxLength);
            parameters.Add(Params.Ministry.Description, input.Description, DbType.String, size: MinistryLimits.TextMaxLength);
        }

        /// <summary>
        /// Adds the columns a member add and update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The dialog values.</param>
        public static void AddMemberParameters(DynamicParameters parameters, MinistryMemberBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.PersonType, input.PersonType, DbType.Int32);
            parameters.Add(Params.Ministry.PersonId, input.PersonId, DbType.Int32);
            parameters.Add(Params.Ministry.ManagementRoleId, input.ManagementRoleId, DbType.Int32);
            parameters.Add(Params.Ministry.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Ministry.DateTo, input.DateTo, DbType.Date);
            parameters.Add(Params.Ministry.Status, input.Status, DbType.Byte);
        }

        #endregion Helpers
    }
}
