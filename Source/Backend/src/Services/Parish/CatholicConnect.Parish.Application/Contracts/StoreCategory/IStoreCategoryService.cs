namespace CatholicConnect.Parish.Application.Contracts.StoreCategory
{
    /// <summary>
    /// Business operations of the Virtual Store categories of the parish: the list, one category and the options for the staff (Read/Write on the feature), and the add,
    /// update and delete of a category.
    /// </summary>
    public interface IStoreCategoryService
    {
        #region GET Methods

        /// <summary>Returns one page of the categories of the parish.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStoreCategoriesAsync(StoreCategoryQueryDTO query);

        /// <summary>Returns one category of the parish with the number of its items.</summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs containing the category.</returns>
        Task<ResultArgs> GetStoreCategoryAsync(int id);

        /// <summary>Returns the categories in use.</summary>
        /// <returns>ResultArgs containing the categories.</returns>
        Task<ResultArgs> GetStoreCategoryOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a category to the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddStoreCategoryAsync(StoreCategoryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a category of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStoreCategoryAsync(StoreCategoryUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a category of the parish that holds no item.</summary>
        /// <param name="id">The category identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteStoreCategoryAsync(int id);

        #endregion DELETE Methods
    }
}
