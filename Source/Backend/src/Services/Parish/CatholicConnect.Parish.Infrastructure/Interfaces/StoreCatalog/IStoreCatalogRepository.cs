namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreCatalog
{
    /// <summary>
    /// Data access of the Virtual Store as the members see it (Parish.usp_StoreCatalog_Manage) for the signed-in user's parish.
    /// </summary>
    public interface IStoreCatalogRepository
    {
        #region GET Methods

        /// <summary>Reads the store banner: the store, its contact, the notice inside its days and the hours.</summary>
        /// <returns>The banner, or null when the parish is gone.</returns>
        Task<StoreCatalogBannerResult?> GetBannerAsync();

        /// <summary>Reads one page of the published items of the categories in use.</summary>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StoreCatalogItemResult>> GetListAsync(StoreCatalogQueryDTO query);

        /// <summary>Reads one published item with its photos.</summary>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        Task<StoreCatalogItemDetailResult?> GetByIdAsync(int id);

        /// <summary>Reads the featured items and the new arrivals.</summary>
        /// <returns>The two lists.</returns>
        Task<StoreCatalogHighlightsResult> GetHighlightsAsync();

        /// <summary>Reads the categories in use that hold a published item, with the counts.</summary>
        /// <returns>The categories.</returns>
        Task<List<StoreCatalogCategoryResult>> GetOptionsAsync();

        /// <summary>Reads the file names of one photo of a published item.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The file names, or null.</returns>
        Task<StoreItemFileResult?> GetImageFileAsync(int itemId, int imageId);

        #endregion GET Methods
    }
}
