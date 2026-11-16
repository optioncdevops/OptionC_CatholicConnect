namespace CatholicConnect.Parish.Infrastructure.Repositories.WorshipPlanner
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IWorshipServiceRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_WorshipService_Manage through IDapperHandler for the parish of UserContextData (the services and, P50, the templates: a template is a
    ///   flagged service); only Result DTOs leave this layer.
    /// </summary>
    public class WorshipServiceRepository(IDapperHandler dapperHandler, UserContextData userContext): IWorshipServiceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the worship services of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Worship Services grid.
        /// Request Flow: IWorshipServiceService.GetServicesAsync() -> IWorshipServiceRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Every live service (@IsTemplate NULL); the paging, search and sort as given (the procedure's default is serviceDate, latest first); the page
        /// and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of WorshipServiceListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<WorshipServiceListResult>> GetListAsync(WorshipServiceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipServiceManage, parameters, async grid => new PagedResult<WorshipServiceListResult>
            {
                Items = [.. await grid.ReadAsync<WorshipServiceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the worship templates of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Worship Templates grid.
        /// Request Flow: IWorshipTemplateService.GetTemplatesAsync() -> IWorshipServiceRepository.GetTemplatesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live templates only (@IsTemplate 1); without a sort column the list is sorted by templatedAt, latest first; the page and the total
        /// count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of WorshipServiceListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<WorshipServiceListResult>> GetTemplatesAsync(WorshipTemplateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            bool defaultSort = string.IsNullOrEmpty(query.SortBy);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.WorshipPlanner.IsTemplate, true, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, defaultSort ? WorshipPlannerLimits.SortByTemplatedAt : query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, defaultSort || query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipServiceManage, parameters, async grid => new PagedResult<WorshipServiceListResult>
            {
                Items = [.. await grid.ReadAsync<WorshipServiceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one worship service of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the service form.
        /// Request Flow: IWorshipServiceService.GetServiceAsync() -> IWorshipServiceRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A service of another parish or a deleted one is not found.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The service, or null.
        /// </remarks>
        /// <param name="id">The service identifier.</param>
        /// <returns>The service, or null.</returns>
        public async Task<WorshipServiceResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var service = await dapperHandler.QueryFirstOrDefaultAsync<WorshipServiceResult>(StoredProcedure.WorshipServiceManage, parameters, CommandType.StoredProcedure);
            return service;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a worship service to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the service form in add mode.
        /// Request Flow: IWorshipServiceService.AddServiceAsync() -> IWorshipServiceRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the title and the start in the parish (P52).
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> AddAsync(WorshipServiceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddServiceParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clones a worship service of the signed-in user's parish with its teams, members, schedule items, songs and rehearsals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clone action of the services and templates grids (P53).
        /// Request Flow: IWorshipServiceService.CloneServiceAsync() -> IWorshipServiceRepository.CloneAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the source as @Id, UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the source, the title and
        /// the start, then copies everything in one transaction (rehearsal dates shifted by the days between the two services, items Active, rehearsals Not Started).
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Six (clone) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The new service and the source.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> CloneAsync(WorshipServiceCloneDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, input.SourceId, DbType.Int32);
            AddServiceParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a worship service of the signed-in user's parish and its template flag.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the service form in edit mode.
        /// Request Flow: IWorshipServiceService.UpdateServiceAsync() -> IWorshipServiceRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the title and the start are checked without the row itself;
        /// IsTemplate sets (stamping TemplatedAt once) or clears the flag.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> UpdateAsync(WorshipServiceUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddServiceParameters(parameters, input);
            parameters.Add(Params.WorshipPlanner.IsTemplate, input.IsTemplate, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a worship service of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the services grid.
        /// Request Flow: IWorshipServiceService.DeleteServiceAsync() -> IWorshipServiceRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="id">The service identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the template flag of a template of the signed-in user's parish; the service itself stays.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the templates grid.
        /// Request Flow: IWorshipTemplateService.RemoveTemplateAsync() -> IWorshipServiceRepository.RemoveTemplateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; a row that is not a live template of the parish is not found.
        /// Repository Interaction: Runs StoredProcedure.WorshipServiceManage with ActionId DefaultNumber.Seven (remove template) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> RemoveTemplateAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipServiceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the columns an add, an update and a clone share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddServiceParameters(DynamicParameters parameters, WorshipServiceBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.WorshipPlanner.Title, input.Title, DbType.String, size: WorshipPlannerLimits.ServiceTitleMaxLength);
            parameters.Add(Params.WorshipPlanner.ServiceDate, input.ServiceDate, DbType.Date);
            parameters.Add(Params.WorshipPlanner.StartsAt, input.StartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.EndsAt, input.EndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.Place, input.Place, DbType.String, size: WorshipPlannerLimits.PlaceMaxLength);
            parameters.Add(Params.WorshipPlanner.ScheduleMemo, input.ScheduleMemo, DbType.String, size: WorshipPlannerLimits.UnboundedTextSize);
        }

        #endregion Helpers
    }
}
