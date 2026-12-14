namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishReadingPlanRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.ParishReadingPlanManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ParishReadingPlanRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishReadingPlanRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish's own reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of reading plans on the Prayer Content tab.
        /// Request Flow: IParishReadingPlanService.GetParishReadingPlansAsync() -> IParishReadingPlanRepository.GetParishReadingPlansAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists only rows of the caller's parish, filters, sorts and pages in SQL and returns the total count in the same call.
        /// Repository Interaction: Runs StoredProcedure.ParishReadingPlanManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishReadingPlanListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishReadingPlanListResult>> GetParishReadingPlansAsync(ParishReadingPlanQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishReadingPlanManage, parameters, async grid => new PagedResult<ParishReadingPlanListResult>
            {
                Items = [.. await grid.ReadAsync<ParishReadingPlanListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one reading plan of the caller's parish with its passages.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit button of the reading plans list loads the passages.
        /// Request Flow: IParishReadingPlanService.GetParishReadingPlanAsync() -> IParishReadingPlanRepository.GetParishReadingPlanAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the plan only when it belongs to the caller's parish and is not deleted.
        /// Repository Interaction: Runs StoredProcedure.ParishReadingPlanManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The plan with its passages in order, or null.
        /// </remarks>
        /// <param name="id">The plan identifier.</param>
        /// <returns>The plan with its passages, or null.</returns>
        public async Task<ParishReadingPlanDetailResult?> GetParishReadingPlanAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var plan = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishReadingPlanManage, parameters, async grid =>
            {
                var header = await grid.ReadSingleOrDefaultAsync<ParishReadingPlanBaseResult>();
                var items = await grid.ReadAsync<ParishReadingPlanItemResult>();
                return header is null ? null : new ParishReadingPlanDetailResult { Id = header.Id, Title = header.Title, Description = header.Description, StartDate = header.StartDate, EndDate = header.EndDate, IsActive = header.IsActive, Items = [.. items] };
            }, CommandType.StoredProcedure);
            return plan;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the reading plans of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: IParishReadingPlanService.SaveParishReadingPlanAsync() -> IParishReadingPlanRepository.SaveParishReadingPlanAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure adds when the identifier is 0, else changes the row of the caller's parish, and stamps the audit columns with the caller.
        /// Repository Interaction: Runs StoredProcedure.ParishReadingPlanManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> SaveParishReadingPlanAsync(ParishReadingPlanDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: PrayerContentLimits.ShortTitleMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: PrayerContentLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.StartDate, input.StartDate?.Date, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.EndDate?.Date, DbType.Date);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.ParishReadingPlan.ItemsJson, CommonMethods.SerializeObject(input.Items), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ParishReadingPlanManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the reading plans of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: IParishReadingPlanService.DeleteParishReadingPlanAsync() -> IParishReadingPlanRepository.DeleteParishReadingPlanAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure soft-deletes only a row of the caller's parish.
        /// Repository Interaction: Runs StoredProcedure.ParishReadingPlanManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 otherwise.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<ContentSaveResult> DeleteParishReadingPlanAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.ParishReadingPlanManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
