namespace CatholicConnect.Donor.Infrastructure.Interfaces.Category
{
    /// <summary>
    /// Repository interface of the charitable organisation donation categories of the Admin (Donor.usp_Category_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by CategoryService; the organisation and the user always come from the token (UserContextData).
    /// </summary>
    public interface ICategoryRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's and the global categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Charitable Organization Donation list.
        /// Request Flow: CategoryService.GetListAsync() -> ICategoryRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Paging, search and sort direction as given; Active and Inactive categories are listed.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and the switch.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<CategoryResult>> GetListAsync(CategoryQueryDTO query);

        /// <summary>
        /// Returns one category of the organisation or the global one.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit load.
        /// Request Flow: CategoryService.GetByIdAsync() -> ICategoryRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.Four.
        /// Response Details: The category, or null.
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>The category, or null.</returns>
        Task<CategoryResult?> GetByIdAsync(int categoryId);

        /// <summary>
        /// Returns the organisation's and the global categories that are not deleted.
        /// </summary>
        /// <remarks>
        /// Purpose: The category selects of the donation screens.
        /// Request Flow: CategoryService.GetPickerAsync() -> ICategoryRepository.GetPickerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.Six.
        /// Response Details: The categories by name.
        /// </remarks>
        /// <returns>The categories.</returns>
        Task<List<CategoryPickerResult>> GetPickerAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Category.
        /// Request Flow: CategoryService.CreateAsync() -> ICategoryRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; CategoryCreateDTOValidator ran before the action.
        /// Business Logic: The trimmed name.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="input">The name.</param>
        /// <returns>The outcome.</returns>
        Task<CategorySaveResult> CreateAsync(CategoryCreateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Category.
        /// Request Flow: CategoryService.UpdateAsync() -> ICategoryRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; CategoryUpdateDTOValidator ran before the action.
        /// Business Logic: The trimmed name.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="input">The category and its name.</param>
        /// <returns>The outcome.</returns>
        Task<CategorySaveResult> UpdateAsync(CategoryUpdateDTO input);

        /// <summary>
        /// Activates or deactivates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate in the action column of Charitable Organization Donation.
        /// Request Flow: CategoryService.ChangeStatusAsync() -> ICategoryRepository.ChangeStatusAsync() -> SQL Server.
        /// Validation Details: None; CategoryStatusDTOValidator ran before the action.
        /// Business Logic: Activate or Deactivate by the status asked for.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.Seven with @IsActive, both directions.
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="input">The category and its new status.</param>
        /// <returns>The outcome.</returns>
        Task<CategorySaveResult> ChangeStatusAsync(CategoryStatusDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a category of the organisation (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete Category.
        /// Request Flow: CategoryService.DeleteAsync() -> ICategoryRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Category_Manage ActionId DefaultNumber.Three.
        /// Response Details: The outcome row (Outcome, CategoryId).
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>The outcome.</returns>
        Task<CategorySaveResult> DeleteAsync(int categoryId);

        #endregion DELETE Methods
    }
}
