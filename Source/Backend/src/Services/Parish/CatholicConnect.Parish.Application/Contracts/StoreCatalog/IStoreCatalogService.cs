namespace CatholicConnect.Parish.Application.Contracts.StoreCatalog
{
    /// <summary>
    /// Business operations of the Virtual Store as the members see it (any role with a right on the feature): the banner, the published items, one item, the
    /// highlights, the category filter and the photos. Nothing is answered while the store is not enabled.
    /// </summary>
    public interface IStoreCatalogService
    {
        #region GET Methods

        /// <summary>Returns the store banner: the store, its contact, the notice inside its days and the hours.</summary>
        /// <returns>ResultArgs containing the banner.</returns>
        Task<ResultArgs> GetCatalogBannerAsync();

        /// <summary>Returns one page of the published items.</summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCatalogItemsAsync(StoreCatalogQueryDTO query);

        /// <summary>Returns one published item with its photos.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        Task<ResultArgs> GetCatalogItemAsync(int id);

        /// <summary>Returns the featured items and the new arrivals.</summary>
        /// <returns>ResultArgs containing the two lists.</returns>
        Task<ResultArgs> GetCatalogHighlightsAsync();

        /// <summary>Returns the categories that hold a published item, with the counts.</summary>
        /// <returns>ResultArgs containing the categories.</returns>
        Task<ResultArgs> GetCatalogOptionsAsync();

        /// <summary>Returns one photo of a published item.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>ResultArgs containing the image.</returns>
        Task<ResultArgs> GetCatalogImageAsync(int itemId, int imageId);

        #endregion GET Methods
    }
}
