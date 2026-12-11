namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreItem
{
    /// <summary>
    /// The columns the staff list, the member catalogue and the item pages of the Virtual Store share: the item, its category, its unit, the availability (worked
    /// out from the quantity), the Featured flag, the main photo, the last update of the quantity and the stale hint.
    /// </summary>
    public class StoreItemBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the unit name (Piece, Pair, Box, Set, Copy), or null.</summary>
        public string? UnitName { get; set; }

        /// <summary>Gets or sets the availability: 1 Available, 2 Low Stock, 3 Out Of Stock.</summary>
        public byte AvailabilityId { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets the main photo (read through the image actions), or null when the item has none.</summary>
        public int? MainImageId { get; set; }

        /// <summary>Gets or sets the time the quantity was last changed (UTC); the "Last Updated" of the pages.</summary>
        public DateTime LastUpdated { get; set; }

        /// <summary>Gets or sets a value indicating whether the quantity was not updated within the store's Stale After days.</summary>
        public bool IsStale { get; set; }
    }

    /// <summary>
    /// One row of the staff item grid (Parish.usp_StoreItem_Manage ActionId 5), and of the print and export.
    /// </summary>
    public class StoreItemListResult: StoreItemBaseResult
    {
        /// <summary>Gets or sets the parish's own code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the quantity available.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the publish status: 1 Draft, 2 Published, 3 Unpublished, 4 Archived.</summary>
        public byte PublishStatus { get; set; }

        /// <summary>Gets or sets the price, or null.</summary>
        public decimal? Price { get; set; }
    }

    /// <summary>
    /// One photo of an item (the second result set of Parish.usp_StoreItem_Manage ActionId 4); the stored file names never leave the server.
    /// </summary>
    public class StoreItemImageResult
    {
        /// <summary>Gets or sets the identifier of the photo.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the client's file name (shown only).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the size of the photo in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Gets or sets a value indicating whether it is the main photo.</summary>
        public bool IsMain { get; set; }
    }

    /// <summary>
    /// One item for the form and the staff view (Parish.usp_StoreItem_Manage ActionId 4): every column of the item including the note for the office, the row
    /// version and the photos.
    /// </summary>
    public class StoreItemResult: StoreItemBaseResult
    {
        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the parish's own code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the short description, or null.</summary>
        public string? ShortDescription { get; set; }

        /// <summary>Gets or sets the full description, or null.</summary>
        public string? FullDescription { get; set; }

        /// <summary>Gets or sets the quantity available.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the unit (a system unit 1 to 5 or a unit of the parish), or null.</summary>
        public int? UnitId { get; set; }

        /// <summary>Gets or sets the low stock level, or null.</summary>
        public int? LowStockLevel { get; set; }

        /// <summary>Gets or sets the price, or null.</summary>
        public decimal? Price { get; set; }

        /// <summary>Gets or sets the note of the price, or null.</summary>
        public string? PriceNote { get; set; }

        /// <summary>Gets or sets the last day of the New tag, or null.</summary>
        public DateTime? NewUntil { get; set; }

        /// <summary>Gets or sets the note for the office, or null (never sent to a member).</summary>
        public string? NotesForOffice { get; set; }

        /// <summary>Gets or sets the publish status: 1 Draft, 2 Published, 3 Unpublished, 4 Archived.</summary>
        public byte PublishStatus { get; set; }

        /// <summary>Gets or sets the row version the update must send back.</summary>
        public long RowVersion { get; set; }

        /// <summary>Gets or sets the time the item was created (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the time the item was last changed (UTC), or null.</summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Gets or sets the store name (for the announcement text).</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Gets or sets the photos of the item.</summary>
        public List<StoreItemImageResult> Images { get; set; } = [];
    }

    /// <summary>
    /// The lists of the item form and the filters of the grid (Parish.usp_StoreItem_Manage ActionId 6, four result sets).
    /// </summary>
    public class StoreItemOptionsResult
    {
        /// <summary>Gets or sets the categories in use.</summary>
        public List<LookupResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the units.</summary>
        public List<LookupResult> Units { get; set; } = [];

        /// <summary>Gets or sets the publish statuses.</summary>
        public List<LookupResult> PublishStatuses { get; set; } = [];

        /// <summary>Gets or sets the availabilities.</summary>
        public List<LookupResult> Availabilities { get; set; } = [];
    }

    /// <summary>
    /// The counts of the Virtual Store dashboard (Parish.usp_StoreItem_GetOverview, first result set): the live items of the parish by publish status, and the published
    /// items by availability. PublishedItems + DraftItems + UnpublishedItems = TotalItems; AvailableItems + LowStockItems + OutOfStockItems = PublishedItems; the archived
    /// items are counted apart and are not in the total.
    /// </summary>
    public class StoreOverviewCountsResult
    {
        /// <summary>Gets or sets the items that are not archived.</summary>
        public int TotalItems { get; set; }

        /// <summary>Gets or sets the published items.</summary>
        public int PublishedItems { get; set; }

        /// <summary>Gets or sets the draft items.</summary>
        public int DraftItems { get; set; }

        /// <summary>Gets or sets the unpublished items.</summary>
        public int UnpublishedItems { get; set; }

        /// <summary>Gets or sets the archived items (not in the total).</summary>
        public int ArchivedItems { get; set; }

        /// <summary>Gets or sets the published items that are Available.</summary>
        public int AvailableItems { get; set; }

        /// <summary>Gets or sets the published items that are Low Stock.</summary>
        public int LowStockItems { get; set; }

        /// <summary>Gets or sets the published items that are Out Of Stock.</summary>
        public int OutOfStockItems { get; set; }
    }

    /// <summary>
    /// The price flags of the store (Parish.usp_StoreItem_GetOverview, second result set): whether the store shows prices and the currency of the prices.
    /// </summary>
    public class StoreOverviewFlagsResult
    {
        /// <summary>Gets or sets a value indicating whether the store shows prices.</summary>
        public bool ShowPrices { get; set; }

        /// <summary>Gets or sets the currency code of the prices, or null.</summary>
        public string? Currency { get; set; }
    }

    /// <summary>
    /// One row of Items by Category (Parish.usp_StoreItem_GetOverview, third result set): a category and the number of its items that are not archived.
    /// </summary>
    public class StoreOverviewCategoryResult
    {
        /// <summary>Gets or sets the category identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of the items of the category that are not archived.</summary>
        public int Items { get; set; }
    }

    /// <summary>
    /// One row of Recently Updated Items (Parish.usp_StoreItem_GetOverview, fourth result set).
    /// </summary>
    public class StoreOverviewItemResult
    {
        /// <summary>Gets or sets the item identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the price, or null.</summary>
        public decimal? Price { get; set; }

        /// <summary>Gets or sets the availability: 1 Available, 2 Low Stock, 3 Out Of Stock.</summary>
        public byte AvailabilityId { get; set; }

        /// <summary>Gets or sets the publish status: 1 Draft, 2 Published, 3 Unpublished.</summary>
        public byte PublishStatus { get; set; }

        /// <summary>Gets or sets the main photo (read through the image actions), or null when the item has none.</summary>
        public int? MainImageId { get; set; }

        /// <summary>Gets or sets the time the item was last changed (UTC), or its creation time when it was never changed.</summary>
        public DateTime LastUpdated { get; set; }
    }

    /// <summary>
    /// The Virtual Store dashboard of the staff (Parish.usp_StoreItem_GetOverview, four result sets): the counts, the price flags, the items by category and the ten
    /// recently updated items.
    /// </summary>
    public class StoreOverviewResult: StoreOverviewCountsResult
    {
        /// <summary>Gets or sets a value indicating whether the store shows prices (the Price column of the recent items is shown only then).</summary>
        public bool ShowPrices { get; set; }

        /// <summary>Gets or sets the currency code of the prices, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets Items by Category: the categories with the most items first (at most 10).</summary>
        public List<StoreOverviewCategoryResult> Categories { get; set; } = [];

        /// <summary>Gets or sets Recently Updated Items: the ten items last changed, the latest first.</summary>
        public List<StoreOverviewItemResult> RecentItems { get; set; } = [];
    }

    /// <summary>
    /// The file names of one photo of an item (Parish.usp_StoreItem_Manage ActionId 13, and Parish.usp_StoreCatalog_Manage ActionId 6).
    /// </summary>
    public class StoreItemFileResult
    {
        /// <summary>Gets or sets the file name under the store folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the remove photo action (ActionId 11) of Parish.usp_StoreItem_Manage.
    /// </summary>
    public class StoreItemImageDeleteResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the file name of the removed photo (the service deletes it), or null when nothing was removed.</summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// One change of the history of an item (Parish.usp_StoreItem_Manage ActionId 14).
    /// </summary>
    public class StoreItemHistoryResult
    {
        /// <summary>Gets or sets what changed: Created, Quantity or PublishStatus.</summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the value before, or null.</summary>
        public string? OldValue { get; set; }

        /// <summary>Gets or sets the value after, or null.</summary>
        public string? NewValue { get; set; }

        /// <summary>Gets or sets the reason, or null.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the name of the user who made the change, or null.</summary>
        public string? ChangedByName { get; set; }

        /// <summary>Gets or sets the time of the change (UTC).</summary>
        public DateTime ChangedAt { get; set; }
    }

    /// <summary>
    /// The text the Announce button puts into a new parish announcement: the title, the body and the photo the announcement can show. The service writes it; the
    /// page opens the existing announcement form with it and nothing is saved here.
    /// </summary>
    public class StoreItemAnnouncementResult
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the announcement title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the announcement text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the main photo to show, or null.</summary>
        public int? MainImageId { get; set; }
    }
}
