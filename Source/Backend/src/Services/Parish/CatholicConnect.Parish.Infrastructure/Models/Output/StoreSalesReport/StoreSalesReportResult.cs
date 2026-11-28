namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreSalesReport
{
    /// <summary>
    /// The money figures of the sales and returns of one day or of a period (Parish.usp_StoreSale_Manage ActionId 12).
    /// </summary>
    public class StoreDailySalesFiguresResult
    {
        /// <summary>Gets or sets the number of sales.</summary>
        public int SalesCount { get; set; }

        /// <summary>Gets or sets the sum of the subtotals.</summary>
        public decimal Subtotal { get; set; }

        /// <summary>Gets or sets the discounts given.</summary>
        public decimal Discount { get; set; }

        /// <summary>Gets or sets the tax charged.</summary>
        public decimal Tax { get; set; }

        /// <summary>Gets or sets the total of the sales.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the number of returns.</summary>
        public int ReturnsCount { get; set; }

        /// <summary>Gets or sets the value refunded for returns.</summary>
        public decimal ReturnsAmount { get; set; }

        /// <summary>Gets or sets the net sales: the total minus the returns.</summary>
        public decimal NetSales { get; set; }
    }

    /// <summary>
    /// One day of the daily sales report (a day that has a sale or a return).
    /// </summary>
    public class StoreDailySalesRowResult: StoreDailySalesFiguresResult
    {
        /// <summary>Gets or sets the parish-local day.</summary>
        public DateTime ReportDate { get; set; }
    }

    /// <summary>
    /// The totals of the daily sales report with the period they cover.
    /// </summary>
    public class StoreDailySalesTotalsResult: StoreDailySalesFiguresResult
    {
        /// <summary>Gets or sets the first day of the period.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period.</summary>
        public DateTime DateTo { get; set; }
    }

    /// <summary>
    /// The daily sales report: one page of days and the totals of the whole period.
    /// </summary>
    public class StoreDailySalesReportResult
    {
        /// <summary>Gets or sets the page of days with the total count.</summary>
        public PagedResult<StoreDailySalesRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the totals of the period.</summary>
        public StoreDailySalesTotalsResult Totals { get; set; } = new();
    }

    /// <summary>
    /// The quantities and amounts of a set of items (ActionId 13).
    /// </summary>
    public class StoreItemSalesFiguresResult
    {
        /// <summary>Gets or sets the units sold.</summary>
        public int QuantitySold { get; set; }

        /// <summary>Gets or sets the units returned.</summary>
        public int QuantityReturned { get; set; }

        /// <summary>Gets or sets the amount sold (line totals).</summary>
        public decimal GrossAmount { get; set; }

        /// <summary>Gets or sets the amount refunded.</summary>
        public decimal RefundedAmount { get; set; }

        /// <summary>Gets or sets the net amount: sold minus refunded.</summary>
        public decimal NetAmount { get; set; }
    }

    /// <summary>
    /// One item of the item sales report.
    /// </summary>
    public class StoreItemSalesRowResult: StoreItemSalesFiguresResult
    {
        /// <summary>Gets or sets the item identifier.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? ItemCode { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the net units: sold minus returned.</summary>
        public int NetQuantity { get; set; }
    }

    /// <summary>
    /// The totals of the item sales report.
    /// </summary>
    public class StoreItemSalesTotalsResult: StoreItemSalesFiguresResult
    {
        /// <summary>Gets or sets the number of items that match the filters.</summary>
        public int TotalItems { get; set; }
    }

    /// <summary>
    /// The item sales report: one page of items and the totals of every matching item.
    /// </summary>
    public class StoreItemSalesReportResult
    {
        /// <summary>Gets or sets the page of items with the total count.</summary>
        public PagedResult<StoreItemSalesRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the totals of every matching item.</summary>
        public StoreItemSalesTotalsResult Totals { get; set; } = new();
    }

    /// <summary>
    /// The received, refunded and net amounts of a set of payments (ActionId 14).
    /// </summary>
    public class StorePaymentFiguresResult
    {
        /// <summary>Gets or sets the number of payments received.</summary>
        public int PaymentsCount { get; set; }

        /// <summary>Gets or sets the amount received (cash is counted net of the change given back).</summary>
        public decimal Received { get; set; }

        /// <summary>Gets or sets the number of refunds paid.</summary>
        public int RefundsCount { get; set; }

        /// <summary>Gets or sets the amount refunded.</summary>
        public decimal Refunds { get; set; }

        /// <summary>Gets or sets the net: received minus refunds.</summary>
        public decimal Net { get; set; }
    }

    /// <summary>
    /// One payment method of the payment summary.
    /// </summary>
    public class StorePaymentMethodRowResult: StorePaymentFiguresResult
    {
        /// <summary>Gets or sets the method (1 Cash, 2 Card, 3 Check, 4 Other).</summary>
        public byte Method { get; set; }

        /// <summary>Gets or sets the word of the method.</summary>
        public string MethodName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The totals of the payment summary with the period they cover.
    /// </summary>
    public class StorePaymentTotalsResult: StorePaymentFiguresResult
    {
        /// <summary>Gets or sets the first day of the period.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period.</summary>
        public DateTime DateTo { get; set; }
    }

    /// <summary>
    /// The payment summary of a period: one row for each method and the totals (a short list, unpaged).
    /// </summary>
    public class StorePaymentSummaryResult
    {
        /// <summary>Gets or sets the rows, one for each method.</summary>
        public List<StorePaymentMethodRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the totals of every method.</summary>
        public StorePaymentTotalsResult Totals { get; set; } = new();
    }
}
