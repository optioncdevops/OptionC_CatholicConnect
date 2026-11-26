namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreItem
{
    /// <summary>
    /// Data access of the Virtual Store items for the staff (Parish.usp_StoreItem_Manage) for the signed-in user's parish and user.
    /// </summary>
    public interface IStoreItemRepository
    {
        #region GET Methods

        /// <summary>Reads one item of the parish with its photos.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        Task<StoreItemResult?> GetByIdAsync(int id);

        /// <summary>Reads one page of the items of the parish.</summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreItemListResult>> GetListAsync(StoreItemQueryDTO query);

        /// <summary>Reads the lists of the item form and the filters of the grid.</summary>
        /// <returns>The categories, units, publish statuses and availabilities.</returns>
        Task<StoreItemOptionsResult> GetOptionsAsync();

        /// <summary>Reads the figures of the Virtual Store dashboard of the parish.</summary>
        /// <returns>The counts, the price flags, the items by category and the recently updated items.</returns>
        Task<StoreOverviewResult> GetOverviewAsync();

        /// <summary>Reads the file names of one photo of an item of the parish.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The file names, or null.</returns>
        Task<StoreItemFileResult?> GetImageFileAsync(int itemId, int imageId);

        /// <summary>Reads the last 20 changes of an item of the parish.</summary>
        /// <param name="itemId">The item.</param>
        /// <returns>The changes, the latest first.</returns>
        Task<List<StoreItemHistoryResult>> GetHistoryAsync(int itemId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds an item to the signed-in user's parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome: the new identifier, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> AddAsync(StoreItemDTO input);

        /// <summary>Records a stored photo of an item of the parish.</summary>
        /// <param name="input">The item, the file names and the size.</param>
        /// <returns>The outcome: the new photo identifier, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> AddImageAsync(StoreItemImageSaveDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates an item of the signed-in user's parish.</summary>
        /// <param name="input">The form with the identifier and the row version.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> UpdateAsync(StoreItemUpdateDTO input);

        /// <summary>Changes the publish status or the Featured flag of one or many items.</summary>
        /// <param name="input">The items and the operation.</param>
        /// <returns>The outcome: the number of items changed, or a StoreSaveStatus for one item that did not change.</returns>
        Task<StoreOutcomeResult> UpdateStatusAsync(StoreItemStatusDTO input);

        /// <summary>Sets or adjusts the quantity of one item.</summary>
        /// <param name="input">The item, the quantity and the reason.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> UpdateQuantityAsync(StoreItemQuantityDTO input);

        /// <summary>Sets the quantity of many items in one transaction.</summary>
        /// <param name="input">The rows and the reason.</param>
        /// <returns>The outcome: the number of items changed, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> UpdateQuantitiesAsync(StoreItemQuantitiesDTO input);

        /// <summary>Makes a photo the main photo of its item.</summary>
        /// <param name="input">The item and the photo.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> UpdateMainImageAsync(StoreItemMainImageDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes (soft delete) a Draft of the parish that was never published.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> DeleteAsync(int id);

        /// <summary>Removes a photo of an item of the parish.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The outcome and the stored file name.</returns>
        Task<StoreItemImageDeleteResult> RemoveImageAsync(int itemId, int imageId);

        #endregion DELETE Methods
    }
}
