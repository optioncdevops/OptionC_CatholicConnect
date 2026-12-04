namespace CatholicConnect.Donor.Infrastructure.Repositories.Category
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICategoryRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Category_Manage through IDapperHandler with the names of Params. Every call passes @OrgId = UserContextData.OrganizationId
    ///   and @UserId = UserContextData.UserId; the procedure changes only the organisation's own rows (the global row is read-only).
    /// </summary>
    public class CategoryRepository(IDapperHandler dapperHandler, UserContextData userContext): ICategoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's and the global categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Charitable Organization Donation list.
        /// Request Flow: CategoryService.GetListAsync() -> CategoryRepository.GetListAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None; CategoryQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, paging, search and sort direction; every not-deleted category is listed, Active and Inactive.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CategoryResult.
        /// </remarks>
        /// <param name="query">Paging, search and the switch.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<CategoryResult>> GetListAsync(CategoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scoped(DefaultNumber.Five);
            RepositoryPaging.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CategoryManage, parameters, async grid => new PagedResult<CategoryResult> { Items = [.. await grid.ReadAsync<CategoryResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one category of the organisation or the global one.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit load.
        /// Request Flow: CategoryService.GetByIdAsync() -> CategoryRepository.GetByIdAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the category.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The category, or null.
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>The category, or null.</returns>
        public async Task<CategoryResult?> GetByIdAsync(int categoryId)
        {
            var parameters = Scoped(DefaultNumber.Four);
            parameters.Add(Params.Common.CategoryId, categoryId, DbType.Int32);
            // Read through a grid like the list (ActionId 5): Dapper caches a row read and the first grid read of the same procedure and type under
            // one key, and the grid's entry carries no parameter reader, so QueryFirstOrDefaultAsync after a list call would send no parameters.
            var row = await dapperHandler.QueryMultipleAsync(StoredProcedure.CategoryManage, parameters, async grid => await grid.ReadFirstOrDefaultAsync<CategoryResult>(), CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the organisation's and the global categories that are Active and not deleted.
        /// </summary>
        /// <remarks>
        /// Purpose: The category selects of the donation screens.
        /// Request Flow: CategoryService.GetPickerAsync() -> CategoryRepository.GetPickerAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 6 (DefaultNumber.Six).
        /// Response Details: The categories by name.
        /// </remarks>
        /// <returns>The categories.</returns>
        public async Task<List<CategoryPickerResult>> GetPickerAsync()
        {
            var rows = await dapperHandler.QueryAsync<CategoryPickerResult>(StoredProcedure.CategoryManage, Scoped(DefaultNumber.Six), CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Category.
        /// Request Flow: CategoryService.CreateAsync() -> CategoryRepository.CreateAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None; CategoryCreateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token and the trimmed name.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="input">The name.</param>
        /// <returns>The outcome.</returns>
        public async Task<CategorySaveResult> CreateAsync(CategoryCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.One);
            parameters.Add(Params.Category.CategoryName, input.CategoryName.Trim(), DbType.String, size: CategoryLimits.NameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CategorySaveResult>(StoredProcedure.CategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Category.
        /// Request Flow: CategoryService.UpdateAsync() -> CategoryRepository.UpdateAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None; CategoryUpdateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the category (Active or Inactive) and the trimmed name.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="input">The category and its name.</param>
        /// <returns>The outcome.</returns>
        public async Task<CategorySaveResult> UpdateAsync(CategoryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Two);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Category.CategoryName, input.CategoryName.Trim(), DbType.String, size: CategoryLimits.NameMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CategorySaveResult>(StoredProcedure.CategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Activates or deactivates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate in the action column of Charitable Organization Donation.
        /// Request Flow: CategoryService.ChangeStatusAsync() -> CategoryRepository.ChangeStatusAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None; CategoryStatusDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the category and its new status (@IsActive); both directions are ActionId 7.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 7 (DefaultNumber.Seven).
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="input">The category and its new status.</param>
        /// <returns>The outcome.</returns>
        public async Task<CategorySaveResult> ChangeStatusAsync(CategoryStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Seven);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<CategorySaveResult>(StoredProcedure.CategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a category of the organisation (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete Category (a deleted category leaves the page; the status is separate, ActionId 7).
        /// Request Flow: CategoryService.DeleteAsync() -> CategoryRepository.DeleteAsync() -> Donor.usp_Category_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the category.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>The outcome.</returns>
        public async Task<CategorySaveResult> DeleteAsync(int categoryId)
        {
            var parameters = Scoped(DefaultNumber.Three);
            parameters.Add(Params.Common.CategoryId, categoryId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CategorySaveResult>(StoredProcedure.CategoryManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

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

        #endregion Helpers
    }
}
