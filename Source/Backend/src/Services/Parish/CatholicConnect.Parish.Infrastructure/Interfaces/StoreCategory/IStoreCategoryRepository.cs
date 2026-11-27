namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreCategory
{
    /// <summary>
    /// Data access of the Virtual Store categories (Parish.usp_StoreCategory_Manage) for the signed-in user's parish and user.
    /// </summary>
    public interface IStoreCategoryRepository
    {
        #region GET Methods

        /// <summary>Reads one category of the parish with the number of its items.</summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>The category, or null.</returns>
        Task<StoreCategoryResult?> GetByIdAsync(int id);

        /// <summary>Reads one page of the categories of the parish.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreCategoryResult>> GetListAsync(StoreCategoryQueryDTO query);

        /// <summary>Reads the categories in use (the Category select of the item form).</summary>
        /// <returns>The categories.</returns>
        Task<List<LookupResult>> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a category to the signed-in user's parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome: the new identifier, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> AddAsync(StoreCategoryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a category of the signed-in user's parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> UpdateAsync(StoreCategoryUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes (soft delete) a category of the signed-in user's parish that holds no item.</summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
