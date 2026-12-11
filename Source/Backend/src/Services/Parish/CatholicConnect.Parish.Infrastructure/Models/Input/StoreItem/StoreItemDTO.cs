namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreItem
{
    /// <summary>
    /// The fields every Virtual Store item save sends (add and update): the category, the name, the code, the descriptions, the quantity, the unit, the low stock
    /// level, the optional price and its note, the Featured flag, the New Until day and the note for the office. The parish and the user are the token's.
    /// </summary>
    public class StoreItemBaseDTO
    {
        /// <summary>Gets or sets the category of the item: a category of the parish that is in use (required).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the item name (required, at most 150 characters; unique in the category).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish's own code, at most 30 characters (unique in the parish), or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the short description shown on the card, at most 250 characters, or null.</summary>
        public string? ShortDescription { get; set; }

        /// <summary>Gets or sets the full description shown on the item page, at most 2,000 characters (plain text), or null.</summary>
        public string? FullDescription { get; set; }

        /// <summary>Gets or sets the opening stock of a new item, 0 to 99,999 (an item edit ignores it: only the stock ledger changes the quantity of an existing item).</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the unit: a system unit (1 Piece, 2 Pair, 3 Box, 4 Set, 5 Copy) or a unit of the parish, or null.</summary>
        public int? UnitId { get; set; }

        /// <summary>Gets or sets the quantity at or below which the item is Low Stock, 0 to 99,998, or null for never.</summary>
        public int? LowStockLevel { get; set; }

        /// <summary>Gets or sets the price, 0.00 to 999,999.99, or null; members see it only when the store shows prices.</summary>
        public decimal? Price { get; set; }

        /// <summary>Gets or sets the note of the price ("Per Box"), at most 50 characters, or null.</summary>
        public string? PriceNote { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is shown first and in the Featured row.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets the last day the item carries the New tag, or null.</summary>
        public DateTime? NewUntil { get; set; }

        /// <summary>Gets or sets the note for the office, at most 1,000 characters; never sent to a member, or null.</summary>
        public string? NotesForOffice { get; set; }
    }

    /// <summary>
    /// Input DTO to add an item: the shared fields and whether the item is published at once ("Save And Publish"). Bound from the JSON body of
    /// StoreItemController.SaveStoreItem.
    /// </summary>
    public class StoreItemDTO: StoreItemBaseDTO
    {
        /// <summary>Gets or sets a value indicating whether the item is saved as Published (true) or as a Draft (false).</summary>
        public bool PublishAfterSave { get; set; }
    }

    /// <summary>
    /// Input DTO to update an item: the shared fields, the identifier and the row version the form was loaded with (a changed item answers 409). Bound from the
    /// JSON body of StoreItemController.UpdateStoreItem.
    /// </summary>
    public class StoreItemUpdateDTO: StoreItemBaseDTO
    {
        /// <summary>Gets or sets the identifier of the item to update.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the row version of the item as the form read it.</summary>
        public long RowVersion { get; set; }
    }

    /// <summary>
    /// Query of the items of the staff list: the shared paging, search (the name or the short description contains the text, the code starts with it) and sort (name,
    /// the default, code, category, quantity, status or updated), and the filters. Bound from the query string of StoreItemController.GetStoreItems and the print and
    /// export actions.
    /// </summary>
    public class StoreItemQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category the list is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the availability the list is filtered by (1 Available, 2 Low Stock, 3 Out Of Stock), or null.</summary>
        public byte? AvailabilityId { get; set; }

        /// <summary>Gets or sets the publish status the list is filtered by (1 to 4), or null for every status but Archived.</summary>
        public byte? PublishStatus { get; set; }

        /// <summary>Gets or sets a value indicating whether only the featured items are listed.</summary>
        public bool FeaturedOnly { get; set; }

        /// <summary>Gets or sets a value indicating whether only the items not updated within the store's Stale After days are listed.</summary>
        public bool StaleOnly { get; set; }
    }

    /// <summary>
    /// Input DTO of the quantity of one item: a new quantity, or an adjustment added to the current one, with a reason. Bound from the JSON body of
    /// StoreItemController.UpdateStoreItemQuantity.
    /// </summary>
    public class StoreItemQuantityDTO
    {
        /// <summary>Gets or sets the item.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the new quantity (0 to 99,999), or the adjustment to add (negative to take away) when IsAdjustment is set.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets a value indicating whether Quantity is added to the current quantity instead of replacing it.</summary>
        public bool IsAdjustment { get; set; }

        /// <summary>Gets or sets the reason ("Count Correction", "Broken"), at most 100 characters (required: the change is an Adjustment movement of the stock ledger).</summary>
        public string? Reason { get; set; }
    }

    /// <summary>
    /// One row of the quantity grid: an item and its new quantity.
    /// </summary>
    public class StoreItemQuantityRowDTO
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the new quantity, 0 to 99,999.</summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// Input DTO of the quantity grid: the new quantity of many items saved at once. Bound from the JSON body of StoreItemController.UpdateStoreItemQuantities.
    /// </summary>
    public class StoreItemQuantitiesDTO
    {
        /// <summary>Gets or sets the rows: one to 200 items, each once.</summary>
        public List<StoreItemQuantityRowDTO> Rows { get; set; } = [];

        /// <summary>Gets or sets the reason of the batch written to every Adjustment movement, at most 100 characters (required).</summary>
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Input DTO of a status change of one or many items: Publish, Unpublish, Archive, Restore, Feature or Unfeature. Bound from the JSON body of
    /// StoreItemController.UpdateStoreItemStatus.
    /// </summary>
    public class StoreItemStatusDTO
    {
        /// <summary>Gets or sets the items: one to 200, each once.</summary>
        public List<int> Ids { get; set; } = [];

        /// <summary>Gets or sets the operation: 1 Publish, 2 Unpublish, 3 Archive, 4 Restore, 5 Feature, 6 Unfeature.</summary>
        public byte Operation { get; set; }
    }

    /// <summary>
    /// Input DTO to add a photo to an item. Bound from the multipart form of StoreItemController.SaveStoreItemImage.
    /// </summary>
    public class StoreItemImageDTO
    {
        /// <summary>Gets or sets the item the photo is added to.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the photo: a JPEG or PNG image of at most 2 MB (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The stored photo the service records: the item, the client's file name (shown only), the server's file name under the store folder and the size.
    /// </summary>
    public class StoreItemImageSaveDTO
    {
        /// <summary>Gets or sets the item the photo belongs to.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the client's file name (without a path, at most 255 characters).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the file name the server chose under the store folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes (at most StoreLimits.MaxImageBytes).</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// Input DTO to choose the main photo of an item. Bound from the JSON body of StoreItemController.UpdateStoreItemMainImage.
    /// </summary>
    public class StoreItemMainImageDTO
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the photo of the item that becomes the main one.</summary>
        public int ImageId { get; set; }
    }
}
