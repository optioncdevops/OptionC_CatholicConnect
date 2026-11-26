namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreCategory
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreCategoryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreCategory_Manage through IDapperHandler with the parish and the user of UserContextData on every action (the procedure scopes every
    ///   row to the parish); only Result DTOs leave this layer.
    /// </summary>
    public class StoreCategoryRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreCategoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one category of the parish with the number of its items.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the category form.
        /// Request Flow: IStoreCategoryService.GetStoreCategoryAsync() -> IStoreCategoryRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A category of another parish, or a deleted one, has no row.
        /// Repository Interaction: Runs StoredProcedure.StoreCategoryManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The category, or null.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The category, or null.</returns>
        public async Task<StoreCategoryResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<StoreCategoryResult>(StoredProcedure.StoreCategoryManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads one page of the categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Categories tab.
        /// Request Flow: IStoreCategoryService.GetStoreCategoriesAsync() -> IStoreCategoryRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The search (the name starts with it), the paging and the sort are passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreCategoryManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreCategoryResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreCategoryResult>> GetListAsync(StoreCategoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreCategoryManage, parameters, async grid => new PagedResult<StoreCategoryResult>
            {
                Items = [.. await grid.ReadAsync<StoreCategoryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the categories in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Category select of the item form (a short list, unpaged).
        /// Request Flow: IStoreCategoryService.GetStoreCategoryOptionsAsync() -> IStoreCategoryRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live categories in use of the parish, in display order then by name.
        /// Repository Interaction: Runs StoredProcedure.StoreCategoryManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryAsync.
        /// Response Details: The categories.
        /// </remarks>
        /// <returns>The categories.</returns>
        public async Task<List<LookupResult>> GetOptionsAsync()
        {
            var rows = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.StoreCategoryManage, Scope(DefaultNumber.Six), CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a category to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IStoreCategoryService.AddStoreCategoryAsync() -> IStoreCategoryRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (CreatedBy); the procedure trims the name and refuses a name the parish already uses.
        /// Repository Interaction: Runs StoredProcedure.StoreCategoryManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> AddAsync(StoreCategoryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: StoreLimits.CategoryNameMaxLength);
            parameters.Add(Params.StoreCategory.Description, input.Description, DbType.String, size: StoreLimits.CategoryDescriptionMaxLength);
            parameters.Add(Params.StoreCategory.DisplayOrder, input.DisplayOrder, DbType.Int16);
            parameters.Add(Params.StoreCategory.IsInUse, input.IsInUse, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreCategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a category of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IStoreCategoryService.UpdateStoreCategoryAsync() -> IStoreCategoryRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy, set only when a value changed); the procedure refuses a name another category uses.
        /// Repository Interaction: Runs StoredProcedure.StoreCategoryManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> UpdateAsync(StoreCategoryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: StoreLimits.CategoryNameMaxLength);
            parameters.Add(Params.StoreCategory.Description, input.Description, DbType.String, size: StoreLimits.CategoryDescriptionMaxLength);
            parameters.Add(Params.StoreCategory.DisplayOrder, input.DisplayOrder, DbType.Int16);
            parameters.Add(Params.StoreCategory.IsInUse, input.IsInUse, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreCategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a category of the signed-in user's parish that holds no item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Categories tab.
        /// Request Flow: IStoreCategoryService.DeleteStoreCategoryAsync() -> IStoreCategoryRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); the procedure refuses a category that still holds an item, an archived one included.
        /// Repository Interaction: Runs StoredProcedure.StoreCategoryManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreCategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
