namespace CatholicConnect.Diocese.Infrastructure.Repositories.Ministry
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMinistryRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Ministry_Manage through IDapperHandler for the kind the caller names, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class MinistryRepository(IDapperHandler dapperHandler, UserContextData userContext): IMinistryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the bodies of a kind in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the list of a ministry screen.
        /// Request Flow: IMinistryService.GetMinistryListAsync() -> IMinistryRepository.GetMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the kind, paging, search and sort and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistrySummaryResult.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistrySummaryResult>> GetMinistryListAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryManage, parameters, async grid => new PagedResult<MinistrySummaryResult>
            {
                Items = [.. await grid.ReadAsync<MinistrySummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of every ministry body of the diocese, all kinds or one, with the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the "Ministries" page.
        /// Request Flow: IMinistryService.GetAllMinistryListAsync() -> MinistryRepository.GetAllMinistryListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The diocese comes from UserContextData; the kind is optional (NULL lists every kind).
        /// Repository Interaction: Runs StoredProcedure.MinistryListAll through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MinistryOverviewResult.
        /// </remarks>
        /// <param name="query">The kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MinistryOverviewResult>> GetAllMinistryListAsync(MinistryOverviewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryListAll, parameters, async grid => new PagedResult<MinistryOverviewResult>
            {
                Items = [.. await grid.ReadAsync<MinistryOverviewResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one body of a kind with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a ministry screen.
        /// Request Flow: IMinistryService.GetMinistryByIdAsync() -> IMinistryRepository.GetMinistryByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the kind and UserContextData.DioceseId, so a body of another diocese or kind is not found.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Four (get) through IDapperHandler.QueryMultipleAsync (the body, then its members).
        /// Response Details: The body with its members, or null.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>The body or null.</returns>
        public async Task<MinistryResult?> GetMinistryByIdAsync(MinistryKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var ministry = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryManage, parameters, async grid =>
            {
                var body = await grid.ReadFirstOrDefaultAsync<MinistryResult>();
                var members = await grid.ReadAsync<MinistryMemberResult>();
                body?.Members = [.. members];
                return body;
            }, CommandType.StoredProcedure);
            return ministry;
        }

        /// <summary>
        /// Reads the office-bearer roles and the people a member may be chosen from.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member form of a ministry screen.
        /// Request Flow: IMinistryService.GetMinistryOptionsAsync() -> IMinistryRepository.GetMinistryOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the search prefix and the number of rows; the procedure returns only active accounts of the diocese.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The roles and the people.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The search prefix and the number of rows.</param>
        /// <returns>The lists.</returns>
        public async Task<MinistryOptionsResult> GetMinistryOptionsAsync(MinistryKind kind, MinistryPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MinistryManage, parameters, async grid => new MinistryOptionsResult
            {
                Roles = [.. await grid.ReadAsync<MinistryRoleResult>()],
                People = [.. await grid.ReadAsync<MinistryPersonResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a body with its first members, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an add form.
        /// Request Flow: IMinistryService.AddMinistryAsync() -> IMinistryRepository.AddMinistryAsync() -> SQL Server.
        /// Validation Details: None; the service and the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the members as one JSON array, UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: the new id or a negative code, and the member a code is about.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The values of the new body.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistryOutcomeResult> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = MinistryParameters.ForSave(kind, input, (int)DefaultNumber.One, userContext.DioceseId);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<MinistryOutcomeResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.Collided };
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a body and, when a list is sent, its members, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an edit form.
        /// Request Flow: IMinistryService.UpdateMinistryAsync() -> IMinistryRepository.UpdateMinistryAsync() -> SQL Server.
        /// Validation Details: None; the service and the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the members as one JSON array (NULL leaves them as they are), UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: 1, 0 or a negative code, and the member a code is about.
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistryOutcomeResult> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = MinistryParameters.ForSave(kind, input, (int)DefaultNumber.Two, userContext.DioceseId);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<MinistryOutcomeResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.Collided };
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a body and its members (soft delete), in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a ministry list.
        /// Request Flow: IMinistryService.DeleteMinistryAsync() -> IMinistryRepository.DeleteMinistryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MinistryManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: 1 or 0 (not found).
        /// </remarks>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The body identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MinistryOutcomeResult> DeleteMinistryAsync(MinistryKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<MinistryOutcomeResult>(StoredProcedure.MinistryManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NotFound };
        }

        #endregion DELETE Methods
    }
}
