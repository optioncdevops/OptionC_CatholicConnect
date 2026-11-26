namespace CatholicConnect.Parish.Application.Contracts.StoreItem
{
    /// <summary>
    /// Business operations of the Virtual Store items for the staff (Read/Write on the feature): the list, one item, the options, a photo, the history, the text of
    /// an announcement, the print and the export; the add, update, status, quantity, photo and delete of items.
    /// </summary>
    public interface IStoreItemService
    {
        #region GET Methods

        /// <summary>Returns one page of the items of the parish.</summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStoreItemsAsync(StoreItemQueryDTO query);

        /// <summary>Returns one item of the parish with its photos.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        Task<ResultArgs> GetStoreItemAsync(int id);

        /// <summary>Returns the lists of the item form and the filters.</summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetStoreItemOptionsAsync();

        /// <summary>Returns the figures of the Virtual Store dashboard of the parish.</summary>
        /// <returns>ResultArgs containing the dashboard figures.</returns>
        Task<ResultArgs> GetStoreItemOverviewAsync();

        /// <summary>Returns one photo of an item of the parish.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>ResultArgs containing the image.</returns>
        Task<ResultArgs> GetStoreItemImageAsync(int itemId, int imageId);

        /// <summary>Returns the last 20 changes of an item of the parish.</summary>
        /// <param name="itemId">The item.</param>
        /// <returns>ResultArgs containing the changes.</returns>
        Task<ResultArgs> GetStoreItemHistoryAsync(int itemId);

        /// <summary>Returns the text and the photo the Announce button puts into a new announcement.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the announcement text.</returns>
        Task<ResultArgs> GetStoreItemAnnouncementAsync(int id);

        /// <summary>Returns the items list ready to print.</summary>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintStoreItemsAsync(StoreItemQueryDTO query);

        /// <summary>Returns the items list as an Excel workbook.</summary>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportStoreItemsAsync(StoreItemQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds an item to the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddStoreItemAsync(StoreItemDTO input);

        /// <summary>Stores a photo and adds it to an item of the parish.</summary>
        /// <param name="input">The item and the photo.</param>
        /// <returns>ResultArgs with the outcome and the new photo identifier.</returns>
        Task<ResultArgs> AddStoreItemImageAsync(StoreItemImageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates an item of the parish.</summary>
        /// <param name="input">The form with the identifier and the row version.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStoreItemAsync(StoreItemUpdateDTO input);

        /// <summary>Publishes, unpublishes, archives, restores, features or unfeatures one or many items.</summary>
        /// <param name="input">The items and the operation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStoreItemStatusAsync(StoreItemStatusDTO input);

        /// <summary>Sets or adjusts the quantity of one item.</summary>
        /// <param name="input">The item, the quantity and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStoreItemQuantityAsync(StoreItemQuantityDTO input);

        /// <summary>Sets the quantity of many items in one transaction.</summary>
        /// <param name="input">The rows and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStoreItemQuantitiesAsync(StoreItemQuantitiesDTO input);

        /// <summary>Makes a photo the main photo of its item.</summary>
        /// <param name="input">The item and the photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStoreItemMainImageAsync(StoreItemMainImageDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a Draft of the parish that was never published.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteStoreItemAsync(int id);

        /// <summary>Removes a photo of an item of the parish, and its file.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveStoreItemImageAsync(int itemId, int imageId);

        #endregion DELETE Methods
    }
}
