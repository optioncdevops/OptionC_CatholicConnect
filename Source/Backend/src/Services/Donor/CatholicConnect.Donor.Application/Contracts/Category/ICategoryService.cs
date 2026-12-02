namespace CatholicConnect.Donor.Application.Contracts.Category
{
    /// <summary>
    /// Service contract of the charitable organisation donation categories of the Admin (legacy GetOrgdonationpurpose, D-A.25).
    /// Acts as the business-logic layer between CategoryController and ICategoryRepository.
    /// </summary>
    public interface ICategoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's and the global categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Charitable Organization Donation list.
        /// Request Flow: CategoryController.GetList() -> ICategoryService.GetListAsync() -> ICategoryRepository.GetListAsync().
        /// Validation Details: CategoryQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls ICategoryRepository.GetListAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging and search (every category is listed with its status).</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(CategoryQueryDTO query);

        /// <summary>
        /// Returns one category of the organisation or the global one.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit load.
        /// Request Flow: CategoryController.GetById() -> ICategoryService.GetByIdAsync() -> ICategoryRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: Another organisation's or a deleted category is NotFound.
        /// Repository Interaction: Calls ICategoryRepository.GetByIdAsync().
        /// Response Details: ResultArgs with the category, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>ResultArgs with the category.</returns>
        Task<ResultArgs> GetByIdAsync(int categoryId);

        /// <summary>
        /// Returns the organisation's and the global categories that are not deleted.
        /// </summary>
        /// <remarks>
        /// Purpose: The category selects of the donation screens.
        /// Request Flow: CategoryController.GetPicker() -> ICategoryService.GetPickerAsync() -> ICategoryRepository.GetPickerAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls ICategoryRepository.GetPickerAsync().
        /// Response Details: ResultArgs with the categories, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the categories.</returns>
        Task<ResultArgs> GetPickerAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Category.
        /// Request Flow: CategoryController.Create() -> ICategoryService.CreateAsync() -> ICategoryRepository.CreateAsync().
        /// Validation Details: CategoryCreateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls ICategoryRepository.CreateAsync().
        /// Response Details: ResultArgs with Created, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="input">The name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(CategoryCreateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Category.
        /// Request Flow: CategoryController.Update() -> ICategoryService.UpdateAsync() -> ICategoryRepository.UpdateAsync().
        /// Validation Details: CategoryUpdateDTOValidator ran before the action.
        /// Business Logic: The global row and another organisation's rows are NotFound.
        /// Repository Interaction: Calls ICategoryRepository.UpdateAsync().
        /// Response Details: ResultArgs with Success, NotFound, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="input">The category and its name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CategoryUpdateDTO input);

        /// <summary>
        /// Activates or deactivates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate in the action column of Charitable Organization Donation.
        /// Request Flow: CategoryController.ChangeStatus() -> ICategoryService.ChangeStatusAsync() -> ICategoryRepository.ChangeStatusAsync().
        /// Validation Details: CategoryStatusDTOValidator ran before the action.
        /// Business Logic: The global row, another organisation's and deleted rows are NotFound.
        /// Repository Interaction: Calls ICategoryRepository.ChangeStatusAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The category and its new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeStatusAsync(CategoryStatusDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a category of the organisation (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete Category.
        /// Request Flow: CategoryController.Delete() -> ICategoryService.DeleteAsync() -> ICategoryRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: The global row and another organisation's rows are NotFound.
        /// Repository Interaction: Calls ICategoryRepository.DeleteAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int categoryId);

        #endregion DELETE Methods
    }
}
