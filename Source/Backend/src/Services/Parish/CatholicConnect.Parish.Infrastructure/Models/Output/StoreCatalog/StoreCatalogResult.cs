namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreCatalog
{
    /// <summary>
    /// One card of the member catalogue (Parish.usp_StoreCatalog_Manage ActionIds 2 and 4): the shared item columns, the item code (shown on the card since script 486),
    /// the short description, the quantity and the price (null when the store does not show them), the note of the price and the New tag. The note for the office and
    /// the publish status never leave the server.
    /// </summary>
    public class StoreCatalogItemResult: StoreItemBaseResult
    {
        /// <summary>Gets or sets the item code of the parish, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the short description, or null.</summary>
        public string? ShortDescription { get; set; }

        /// <summary>Gets or sets the quantity available to order (the physical stock less what open orders have reserved, script 584), or null when the store shows only the status.</summary>
        public int? Quantity { get; set; }

        /// <summary>Gets or sets the price, or null when the store does not show prices or the item has none.</summary>
        public decimal? Price { get; set; }

        /// <summary>Gets or sets the note of the price, or null.</summary>
        public string? PriceNote { get; set; }

        /// <summary>Gets or sets a value indicating whether the item carries the New tag today.</summary>
        public bool IsNew { get; set; }
    }

    /// <summary>
    /// One photo of a published item (the second result set of Parish.usp_StoreCatalog_Manage ActionId 3).
    /// </summary>
    public class StoreCatalogImageResult
    {
        /// <summary>Gets or sets the identifier of the photo.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether it is the main photo.</summary>
        public bool IsMain { get; set; }
    }

    /// <summary>
    /// One published item for the Item Details page (Parish.usp_StoreCatalog_Manage ActionId 3): the card columns, the full description and the photos.
    /// </summary>
    public class StoreCatalogItemDetailResult: StoreCatalogItemResult
    {
        /// <summary>Gets or sets the full description, or null.</summary>
        public string? FullDescription { get; set; }

        /// <summary>Gets or sets the photos of the item.</summary>
        public List<StoreCatalogImageResult> Images { get; set; } = [];
    }

    /// <summary>
    /// The member banner (Parish.usp_StoreCatalog_Manage ActionId 1): the store, its contact, the notice inside its days and the hours. It is answered while the
    /// store is not enabled too (IsEnabled false), so the page can say the store is not available.
    /// </summary>
    public class StoreCatalogBannerResult: StoreSettingBaseResult
    {
    }

    /// <summary>
    /// The highlights of the catalogue (Parish.usp_StoreCatalog_Manage ActionId 4, two result sets): the featured items and the new arrivals, at most twelve each.
    /// </summary>
    public class StoreCatalogHighlightsResult
    {
        /// <summary>Gets or sets the featured items.</summary>
        public List<StoreCatalogItemResult> Featured { get; set; } = [];

        /// <summary>Gets or sets the new arrivals (items inside their New Until day).</summary>
        public List<StoreCatalogItemResult> NewArrivals { get; set; } = [];
    }

    /// <summary>
    /// One category of the catalogue filter (Parish.usp_StoreCatalog_Manage ActionId 5): a category in use that holds a published item, with the count.
    /// </summary>
    public class StoreCatalogCategoryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of published items of the category.</summary>
        public int PublishedItems { get; set; }
    }
}
