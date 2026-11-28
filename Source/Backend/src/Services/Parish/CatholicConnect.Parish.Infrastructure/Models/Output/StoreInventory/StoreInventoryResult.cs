namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreInventory
{
    /// <summary>
    /// The outcome row of a stock posting (Parish.usp_StoreInventory_Manage ActionIds 1 to 4 and 10): 1 done, the number of items changed (a bulk adjustment), or a
    /// <see cref="StoreSaveStatus"/>.
    /// </summary>
    public class StoreStockPostResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the movement posted (the original movement of a repeated submission), or null when nothing was posted.</summary>
        public long? MovementId { get; set; }

        /// <summary>Gets or sets the physical stock before the movement, or null.</summary>
        public int? QuantityBefore { get; set; }

        /// <summary>Gets or sets the physical stock after the movement, or null.</summary>
        public int? QuantityAfter { get; set; }

        /// <summary>Gets or sets a value indicating whether the key of the submission had already been posted (nothing was posted again).</summary>
        public bool Replayed { get; set; }
    }

    /// <summary>
    /// One row of the stock balance (ActionId 6) or of the low stock list (ActionId 9): the item, its quantity, its low stock level and its availability.
    /// </summary>
    public class StoreStockBalanceResult
    {
        /// <summary>Gets or sets the item identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the unit name, or null.</summary>
        public string? UnitName { get; set; }

        /// <summary>Gets or sets the physical stock.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the quantity reserved by open orders (script 583).</summary>
        public int Reserved { get; set; }

        /// <summary>Gets or sets the quantity available to sell or order: the physical stock less the reserved quantity, never below 0.</summary>
        public int Available { get; set; }

        /// <summary>Gets or sets the low stock level of the item, else the store's default, or null for none.</summary>
        public int? LowStockLevel { get; set; }

        /// <summary>Gets or sets the availability: 1 Available, 2 Low Stock, 3 Out Of Stock (computed on the physical stock).</summary>
        public byte AvailabilityId { get; set; }

        /// <summary>Gets or sets the instant (UTC) the quantity last changed.</summary>
        public DateTime LastUpdated { get; set; }
    }

    /// <summary>
    /// The three cards of the stock balance (ActionId 7).
    /// </summary>
    public class StoreStockSummaryResult
    {
        /// <summary>Gets or sets the number of items that are not archived.</summary>
        public int TotalItems { get; set; }

        /// <summary>Gets or sets the number of items at or below their low stock level that still have stock.</summary>
        public int LowStockItems { get; set; }

        /// <summary>Gets or sets the number of items out of stock.</summary>
        public int OutOfStockItems { get; set; }
    }

    /// <summary>
    /// One movement of the stock history (ActionId 5).
    /// </summary>
    public class StoreStockMovementResult
    {
        /// <summary>Gets or sets the movement identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the item identifier.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? ItemCode { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the movement type: 1 Opening, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal.</summary>
        public byte MovementType { get; set; }

        /// <summary>Gets or sets the signed change of the quantity.</summary>
        public int QuantityChange { get; set; }

        /// <summary>Gets or sets the stock before the movement.</summary>
        public int QuantityBefore { get; set; }

        /// <summary>Gets or sets the stock after the movement.</summary>
        public int QuantityAfter { get; set; }

        /// <summary>Gets or sets the source of a Stock In (1 Purchase, 2 Donation), or null.</summary>
        public byte? SourceType { get; set; }

        /// <summary>Gets or sets the reason code of a Stock Out (1 Damage, 2 Loss, 3 Internal Use, 4 Free Distribution), or null.</summary>
        public byte? ReasonCode { get; set; }

        /// <summary>Gets or sets the reason, or null.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the reference, or null.</summary>
        public string? Reference { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the parish-local day of the movement.</summary>
        public DateTime MovementDate { get; set; }

        /// <summary>Gets or sets the movement a reversal undoes, or null.</summary>
        public long? LinkedMovementId { get; set; }

        /// <summary>Gets or sets a value indicating whether the movement can still be reversed (it is not a reversal and not reversed).</summary>
        public bool CanReverse { get; set; }

        /// <summary>Gets or sets a value indicating whether a reversal of the movement exists.</summary>
        public bool IsReversed { get; set; }

        /// <summary>Gets or sets the name of the user who recorded the movement, or null.</summary>
        public string? RecordedBy { get; set; }

        /// <summary>Gets or sets the instant (UTC) the movement was recorded.</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The movements of one item in a period of the movement report (ActionId 8): the opening balance, the receipts, the issues, the adjustments, the reversals and the
    /// closing balance (opening + receipts - issues + adjustments + reversals).
    /// </summary>
    public class StoreMovementReportRowResult
    {
        /// <summary>Gets or sets the item identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the stock before the first day of the period.</summary>
        public int OpeningBalance { get; set; }

        /// <summary>Gets or sets the stock received in the period (opening stock and Stock In).</summary>
        public int Receipts { get; set; }

        /// <summary>Gets or sets the stock issued in the period (Stock Out), as a positive number.</summary>
        public int Issues { get; set; }

        /// <summary>Gets or sets the net of the adjustments of the period.</summary>
        public int Adjustments { get; set; }

        /// <summary>Gets or sets the net of the reversals of the period.</summary>
        public int Reversals { get; set; }

        /// <summary>Gets or sets the stock at the end of the last day of the period.</summary>
        public int ClosingBalance { get; set; }
    }

    /// <summary>
    /// The totals of the whole movement report (every matching item, not only the page).
    /// </summary>
    public class StoreMovementReportTotalsResult
    {
        /// <summary>Gets or sets the sum of the opening balances.</summary>
        public int OpeningBalance { get; set; }

        /// <summary>Gets or sets the sum of the receipts.</summary>
        public int Receipts { get; set; }

        /// <summary>Gets or sets the sum of the issues.</summary>
        public int Issues { get; set; }

        /// <summary>Gets or sets the sum of the adjustments.</summary>
        public int Adjustments { get; set; }

        /// <summary>Gets or sets the sum of the reversals.</summary>
        public int Reversals { get; set; }

        /// <summary>Gets or sets the sum of the closing balances.</summary>
        public int ClosingBalance { get; set; }
    }

    /// <summary>
    /// The movement report: one page of items and the totals of every matching item.
    /// </summary>
    public class StoreMovementReportResult
    {
        /// <summary>Gets or sets the page of items and the total count.</summary>
        public PagedResult<StoreMovementReportRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the totals of every matching item.</summary>
        public StoreMovementReportTotalsResult Totals { get; set; } = new();
    }

    /// <summary>
    /// One item option of the stock forms (ActionId 11).
    /// </summary>
    public class StoreStockItemOptionResult
    {
        /// <summary>Gets or sets the item identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the physical stock.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the unit name, or null.</summary>
        public string? UnitName { get; set; }
    }
}
