namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreReturn
{
    /// <summary>
    /// The outcome row of a new return (Parish.usp_StoreSale_Manage ActionId 7): <see cref="StoreOutcomeResult.Result"/> is 1 when done (also for a repeated submission), 0 when the
    /// sale or a line is not found, or a <see cref="StoreSaveStatus"/> or <see cref="StoreSaleStatus"/> value.
    /// </summary>
    public class StoreReturnOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the return saved (the first return of a repeated submission), or null.</summary>
        public long? ReturnId { get; set; }

        /// <summary>Gets or sets the return number, or null.</summary>
        public string? ReturnNumber { get; set; }

        /// <summary>Gets or sets the amount refunded, or null.</summary>
        public decimal? RefundAmount { get; set; }

        /// <summary>Gets or sets a value indicating whether the key of the submission had already been saved (nothing was saved again).</summary>
        public bool Replayed { get; set; }

        /// <summary>Gets or sets the sale line that made the return fail, or null.</summary>
        public long? FailedLineId { get; set; }
    }

    /// <summary>
    /// The columns of a return the list and the header share (ActionIds 8 and 9).
    /// </summary>
    public class StoreReturnBaseResult
    {
        /// <summary>Gets or sets the return identifier.</summary>
        public long ReturnId { get; set; }

        /// <summary>Gets or sets the return number.</summary>
        public string ReturnNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish-local day of the return.</summary>
        public DateTime ReturnDate { get; set; }

        /// <summary>Gets or sets the sale the units came from.</summary>
        public long SaleId { get; set; }

        /// <summary>Gets or sets the receipt number of that sale.</summary>
        public string ReceiptNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the walk-in customer name of that sale, or null.</summary>
        public string? CustomerName { get; set; }

        /// <summary>Gets or sets the reason of the return.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the refund method (1 Cash, 2 Card, 3 Check, 4 Other).</summary>
        public byte RefundMethod { get; set; }

        /// <summary>Gets or sets the word of the refund method.</summary>
        public string RefundMethodName { get; set; } = string.Empty;

        /// <summary>Gets or sets the refund amount.</summary>
        public decimal RefundAmount { get; set; }
    }

    /// <summary>
    /// One row of the returns list (ActionId 8).
    /// </summary>
    public class StoreReturnRowResult: StoreReturnBaseResult
    {
        /// <summary>Gets or sets the number of units returned.</summary>
        public int UnitCount { get; set; }

        /// <summary>Gets or sets the name of the user who approved the refund, or null.</summary>
        public string? ApprovedByName { get; set; }
    }

    /// <summary>
    /// The count and the total refunded of every return that matches the filters (ActionId 8, second set).
    /// </summary>
    public class StoreReturnTotalsResult
    {
        /// <summary>Gets or sets the number of returns that match the filters.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets the total refunded.</summary>
        public decimal RefundTotal { get; set; }
    }

    /// <summary>
    /// The returns list: one page and the totals of every matching return.
    /// </summary>
    public class StoreReturnListResult
    {
        /// <summary>Gets or sets the page of returns with the total count.</summary>
        public PagedResult<StoreReturnRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the totals of every matching return.</summary>
        public StoreReturnTotalsResult Totals { get; set; } = new();
    }

    /// <summary>
    /// The header of one return (ActionId 9, first set).
    /// </summary>
    public class StoreReturnHeaderResult: StoreReturnBaseResult
    {
        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets when the return was saved (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the name of the user who approved the refund, or null.</summary>
        public string? ApprovedByName { get; set; }

        /// <summary>Gets or sets the currency code of the sale, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the name of the store, or null.</summary>
        public string? StoreName { get; set; }
    }

    /// <summary>
    /// One line of a return (ActionId 9, second set).
    /// </summary>
    public class StoreReturnLineResult
    {
        /// <summary>Gets or sets the return line identifier.</summary>
        public long ReturnLineId { get; set; }

        /// <summary>Gets or sets the sale line returned from.</summary>
        public long SaleLineId { get; set; }

        /// <summary>Gets or sets the item identifier.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name at the time of the sale.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item code at the time of the sale, or null.</summary>
        public string? ItemCode { get; set; }

        /// <summary>Gets or sets the quantity returned.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the amount refunded for the line.</summary>
        public decimal RefundAmount { get; set; }

        /// <summary>Gets or sets a value indicating whether the units went back to stock.</summary>
        public bool Restock { get; set; }
    }

    /// <summary>
    /// One return as the screen shows it: the header and the lines.
    /// </summary>
    public class StoreReturnDetailResult
    {
        /// <summary>Gets or sets the header.</summary>
        public StoreReturnHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the lines.</summary>
        public List<StoreReturnLineResult> Lines { get; set; } = [];
    }
}
