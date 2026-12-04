namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreInventory
{
    /// <summary>
    /// The fields every single stock posting sends (Stock In, Stock Out and Adjustment): the item, the parish-local day, the reference, the notes and the key of the
    /// submission. The parish and the user are the token's.
    /// </summary>
    public class StoreStockBaseDTO
    {
        /// <summary>Gets or sets the item of the movement (required).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the parish-local day of the movement, or null for today; not in the future and not older than five years.</summary>
        public DateTime? MovementDate { get; set; }

        /// <summary>Gets or sets the reference (a purchase order, a donor, an event), at most 100 characters, or null.</summary>
        public string? Reference { get; set; }

        /// <summary>Gets or sets the notes, at most 500 characters, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the key of this submission (at most 64 characters; the client sends a new one for each submission): a repeated key posts nothing twice.</summary>
        public string? IdempotencyKey { get; set; }
    }

    /// <summary>
    /// One row of the Stock In grid: an item and the quantity received.
    /// </summary>
    public class StoreStockInRowDTO
    {
        /// <summary>The item that received stock.</summary>
        public int ItemId { get; set; }

        /// <summary>The quantity received (1 to 99,999).</summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// Input DTO of the Stock In grid: many items received together from one source on one day. Bound from the JSON body of StoreInventoryController.SaveBulkStockIn.
    /// </summary>
    public class StoreBulkStockInDTO
    {
        /// <summary>The items and their quantities (1 to 200 different items).</summary>
        public List<StoreStockInRowDTO> Rows { get; set; } = [];

        /// <summary>Where the stock came from: 1 Purchase, 2 Donation.</summary>
        public byte SourceType { get; set; }

        /// <summary>The parish-local day the stock came, or null for today.</summary>
        public DateTime? MovementDate { get; set; }

        /// <summary>A reference of the delivery, for example a purchase order.</summary>
        public string? Reference { get; set; }

        /// <summary>Notes about the delivery.</summary>
        public string? Notes { get; set; }

        /// <summary>The key of this submission; a repeated key posts nothing twice.</summary>
        public string? IdempotencyKey { get; set; }
    }

    /// <summary>
    /// Input DTO of a Stock In: the quantity received and where it came from. Bound from the JSON body of StoreInventoryController.SaveStockIn.
    /// </summary>
    public class StoreStockInDTO: StoreStockBaseDTO
    {
        /// <summary>Gets or sets the quantity received, 1 to 99,999.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the source: 1 Purchase, 2 Donation (required).</summary>
        public byte SourceType { get; set; }
    }

    /// <summary>
    /// Input DTO of a Stock Out: the quantity taken out and why. Bound from the JSON body of StoreInventoryController.SaveStockOut.
    /// </summary>
    public class StoreStockOutDTO: StoreStockBaseDTO
    {
        /// <summary>Gets or sets the quantity taken out, 1 to 99,999; not above the physical stock.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the reason: 1 Damage, 2 Loss, 3 Internal Use, 4 Free Distribution (required).</summary>
        public byte ReasonCode { get; set; }
    }

    /// <summary>
    /// Input DTO of an Adjustment: the counted quantity and the reason; the difference is recorded, never overwritten. Bound from the JSON body of
    /// StoreInventoryController.SaveAdjustment.
    /// </summary>
    public class StoreAdjustmentDTO: StoreStockBaseDTO
    {
        /// <summary>Gets or sets the quantity counted on the shelf, 0 to 99,999.</summary>
        public int CountedQuantity { get; set; }

        /// <summary>Gets or sets the reason (required), at most 250 characters.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of a bulk adjustment: an item, its counted quantity and an optional reason of its own.
    /// </summary>
    public class StoreAdjustmentRowDTO
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the quantity counted, 0 to 99,999.</summary>
        public int CountedQuantity { get; set; }

        /// <summary>Gets or sets the reason of this row, at most 250 characters, or null to use the reason of the batch.</summary>
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Input DTO of a bulk adjustment: the counted quantity of many items saved at once, one Adjustment movement for each changed item. Bound from the JSON body of
    /// StoreInventoryController.SaveBulkAdjustment.
    /// </summary>
    public class StoreBulkAdjustmentDTO
    {
        /// <summary>Gets or sets the rows: one to 200 items, each once.</summary>
        public List<StoreAdjustmentRowDTO> Rows { get; set; } = [];

        /// <summary>Gets or sets the reason of the batch, used for a row that has none, at most 250 characters; every row needs its own or this one.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the parish-local day of the adjustments, or null for today.</summary>
        public DateTime? MovementDate { get; set; }

        /// <summary>Gets or sets the key of this submission (at most 64 characters): a repeated key posts nothing twice.</summary>
        public string? IdempotencyKey { get; set; }
    }

    /// <summary>
    /// Input DTO of a Reversal: the movement to undo and the reason. Bound from the JSON body of StoreInventoryController.ReverseMovement.
    /// </summary>
    public class StoreReversalDTO
    {
        /// <summary>Gets or sets the movement to reverse (not a reversal, not already reversed).</summary>
        public long MovementId { get; set; }

        /// <summary>Gets or sets the reason (required), at most 250 characters.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the key of this submission (at most 64 characters): a repeated key posts nothing twice.</summary>
        public string? IdempotencyKey { get; set; }
    }

    /// <summary>
    /// Query of the stock balance: the shared paging, search (the name contains the text, the code starts with it) and sort (name, the default, code, category or
    /// quantity), and the filters. Bound from the query string of StoreInventoryController.GetStockBalance and the print and export actions.
    /// </summary>
    public class StoreStockBalanceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category the list is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the availability the list is filtered by (1 Available, 2 Low Stock, 3 Out Of Stock), or null.</summary>
        public byte? AvailabilityId { get; set; }
    }

    /// <summary>
    /// Query of the low stock list: the shared paging, search and sort (name, the default, or quantity), and the category filter. Bound from the query string of
    /// StoreInventoryController.GetLowStock and its print and export actions.
    /// </summary>
    public class StoreLowStockQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category the list is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// Query of the stock history: the shared paging, search (the item name contains the text, the item code or the reference starts with it) and sort (date, the
    /// default and newest first, item, type or quantity), and the filters. Bound from the query string of StoreInventoryController.GetStockMovements and its print
    /// and export actions.
    /// </summary>
    public class StoreStockMovementQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the item the history is filtered by, or null for every item.</summary>
        public int? ItemId { get; set; }

        /// <summary>Gets or sets the category the history is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the movement type the history is filtered by (1 Opening, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal), or null.</summary>
        public byte? MovementType { get; set; }

        /// <summary>Gets or sets the first day of the history, or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the history, or null.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query of the movement report of a period: the shared paging, search and sort (name, the default, code or closing), and the filters; the period is the
    /// parish-local days, by default this month up to today. Bound from the query string of StoreInventoryController.GetMovementReport.
    /// </summary>
    public class StoreMovementReportQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category the report is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the item the report is filtered by, or null for every item.</summary>
        public int? ItemId { get; set; }

        /// <summary>Gets or sets the first day of the period, or null for the first day of the month of DateTo.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period, or null for today.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query of the item options of the stock forms: at most 50 items that are not archived. Bound from the query string of StoreInventoryController.GetStockItemOptions.
    /// </summary>
    public class StoreStockItemOptionsQueryDTO
    {
        /// <summary>Gets or sets the text the item name contains or the item code starts with, or null.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the category the options are filtered by, or null.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets an item that is always among the options (the item of an open form), or null.</summary>
        public int? ItemId { get; set; }
    }
}
