namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreSale
{
    /// <summary>
    /// The refusals of the sales procedure (Parish.usp_StoreSale_Manage, script 582) in addition to the codes of <see cref="StoreSaveStatus"/>: 0 not found, -11 quantity or amount out
    /// of range, -13 reason required and -17 date invalid keep their meaning. The values are fixed once stored in the procedure.
    /// </summary>
    public enum StoreSaleStatus
    {
        /// <summary>A payment reference looks like a card number (13 or more digits); a card number is never stored.</summary>
        ReferenceInvalid = -30,

        /// <summary>The submission key was already used with other values.</summary>
        KeyConflict = -29,

        /// <summary>A sale has no line or more than 100 lines.</summary>
        LinesInvalid = -28,

        /// <summary>The payment method or the refund method is not 1 to 4.</summary>
        MethodInvalid = -27,

        /// <summary>A return quantity is more than what can still be returned from the sale line.</summary>
        ReturnQuantityTooHigh = -26,

        /// <summary>The return period of the sale has passed.</summary>
        ReturnPeriodPassed = -25,

        /// <summary>An item cannot be sold: it is archived, has no price or is not an item of the parish.</summary>
        ItemNotSellable = -24,

        /// <summary>The stock is not enough for a line of the sale.</summary>
        SaleStockShort = -23,

        /// <summary>The payments do not cover the total, or the change is not covered by the cash paid.</summary>
        PaymentInsufficient = -22,

        /// <summary>The discount is above the limit of the role of the caller.</summary>
        DiscountNotAllowed = -21
    }

    /// <summary>
    /// The outcome row of a new sale (Parish.usp_StoreSale_Manage ActionId 1): <see cref="StoreOutcomeResult.Result"/> is 1 when done (also for a repeated submission), 0 when a member
    /// is not found, or a <see cref="StoreSaveStatus"/> or <see cref="StoreSaleStatus"/> value.
    /// </summary>
    public class StoreSaleOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the sale saved (the first sale of a repeated submission), or null.</summary>
        public long? SaleId { get; set; }

        /// <summary>Gets or sets the receipt number of the sale, or null.</summary>
        public string? ReceiptNumber { get; set; }

        /// <summary>Gets or sets the total of the sale, or null.</summary>
        public decimal? Total { get; set; }

        /// <summary>Gets or sets the change to give back to the customer, or null.</summary>
        public decimal? ChangeDue { get; set; }

        /// <summary>Gets or sets a value indicating whether the key of the submission had already been saved (nothing was saved again).</summary>
        public bool Replayed { get; set; }

        /// <summary>Gets or sets the item that made the sale fail (not sellable or not enough stock), or null.</summary>
        public int? FailedItemId { get; set; }
    }

    /// <summary>
    /// The columns the sales history and the receipt header share (ActionIds 3 and 2).
    /// </summary>
    public class StoreSaleBaseResult
    {
        /// <summary>Gets or sets the sale identifier.</summary>
        public long SaleId { get; set; }

        /// <summary>Gets or sets the receipt number.</summary>
        public string ReceiptNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish-local day of the sale.</summary>
        public DateTime SaleDate { get; set; }

        /// <summary>Gets or sets the member who bought, or null.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the name of a walk-in customer, or null.</summary>
        public string? CustomerName { get; set; }

        /// <summary>Gets or sets the subtotal.</summary>
        public decimal Subtotal { get; set; }

        /// <summary>Gets or sets the discount.</summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>Gets or sets the tax.</summary>
        public decimal TaxAmount { get; set; }

        /// <summary>Gets or sets the total.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the sale status (1 Completed, 2 Partially Returned, 3 Fully Returned).</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets when the sale was saved (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One row of the sales history (ActionId 3).
    /// </summary>
    public class StoreSaleRowResult: StoreSaleBaseResult
    {
        /// <summary>Gets or sets the number of units sold.</summary>
        public int ItemCount { get; set; }

        /// <summary>Gets or sets the payment methods used as a text (for example "Cash, Card"), or null.</summary>
        public string? PaymentMethods { get; set; }
    }

    /// <summary>
    /// The header of one sale with the store details a receipt shows (ActionId 2, first set).
    /// </summary>
    public class StoreSaleHeaderResult: StoreSaleBaseResult
    {
        /// <summary>Gets or sets the name of the member who bought, or null.</summary>
        public string? MemberName { get; set; }

        /// <summary>Gets or sets the discount type (1 percent, 2 amount), or null.</summary>
        public byte? DiscountType { get; set; }

        /// <summary>Gets or sets the discount value typed (the percent or the amount).</summary>
        public decimal DiscountValue { get; set; }

        /// <summary>Gets or sets the tax rate of the sale in percent.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the amount paid.</summary>
        public decimal AmountPaid { get; set; }

        /// <summary>Gets or sets the change given back.</summary>
        public decimal ChangeDue { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the user who saved the sale, or null.</summary>
        public int? CreatedBy { get; set; }

        /// <summary>Gets or sets the name of the user who saved the sale, or null.</summary>
        public string? CreatedByName { get; set; }

        /// <summary>Gets or sets the name of the store, or null.</summary>
        public string? StoreName { get; set; }

        /// <summary>Gets or sets the location of the store, or null.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the contact phone of the store, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the footer text of the receipt, or null.</summary>
        public string? ReceiptFooter { get; set; }

        /// <summary>Gets or sets the amount already refunded for the sale.</summary>
        public decimal RefundedTotal { get; set; }

        /// <summary>Gets or sets the days after the sale in which a return is accepted, or null for no limit.</summary>
        public int? ReturnPeriodDays { get; set; }

        /// <summary>Gets or sets the last day a return is accepted, or null for no limit.</summary>
        public DateTime? ReturnAllowedUntil { get; set; }

        /// <summary>Gets or sets a value indicating whether a return can still be made (the period is open and a unit is left).</summary>
        public bool CanReturn { get; set; }
    }

    /// <summary>
    /// One line of a sale (ActionId 2, second set).
    /// </summary>
    public class StoreSaleLineResult
    {
        /// <summary>Gets or sets the sale line identifier.</summary>
        public long LineId { get; set; }

        /// <summary>Gets or sets the item identifier, or null for the delivery fee line of a delivery order (a line without an item that is already counted as returned).</summary>
        public int? ItemId { get; set; }

        /// <summary>Gets or sets the item name at the time of the sale.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item code at the time of the sale, or null.</summary>
        public string? ItemCode { get; set; }

        /// <summary>Gets or sets the quantity sold.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the unit price at the time of the sale.</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Gets or sets the line subtotal (price times quantity).</summary>
        public decimal LineSubtotal { get; set; }

        /// <summary>Gets or sets the share of the sale discount.</summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>Gets or sets the tax of the line.</summary>
        public decimal TaxAmount { get; set; }

        /// <summary>Gets or sets the line total.</summary>
        public decimal LineTotal { get; set; }

        /// <summary>Gets or sets the units already returned.</summary>
        public int ReturnedQuantity { get; set; }

        /// <summary>Gets or sets the units that can still be returned.</summary>
        public int ReturnableQuantity { get; set; }

        /// <summary>Gets or sets the amount already refunded.</summary>
        public decimal RefundedAmount { get; set; }
    }

    /// <summary>
    /// One payment of a sale (ActionId 2, third set).
    /// </summary>
    public class StoreSalePaymentResult
    {
        /// <summary>Gets or sets the payment identifier.</summary>
        public long PaymentId { get; set; }

        /// <summary>Gets or sets the method (1 Cash, 2 Card, 3 Check, 4 Other).</summary>
        public byte Method { get; set; }

        /// <summary>Gets or sets the word of the method.</summary>
        public string MethodName { get; set; } = string.Empty;

        /// <summary>Gets or sets the amount received.</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the reference, or null.</summary>
        public string? Reference { get; set; }
    }

    /// <summary>
    /// One return of a sale (ActionId 2, fourth set).
    /// </summary>
    public class StoreSaleReturnResult
    {
        /// <summary>Gets or sets the return identifier.</summary>
        public long ReturnId { get; set; }

        /// <summary>Gets or sets the return number.</summary>
        public string ReturnNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish-local day of the return.</summary>
        public DateTime ReturnDate { get; set; }

        /// <summary>Gets or sets the refund amount.</summary>
        public decimal RefundAmount { get; set; }

        /// <summary>Gets or sets the refund method (1 Cash, 2 Card, 3 Check, 4 Other).</summary>
        public byte RefundMethod { get; set; }
    }

    /// <summary>
    /// One sale as the receipt and the return form show it: the header, the lines, the payments and the returns.
    /// </summary>
    public class StoreSaleDetailResult
    {
        /// <summary>Gets or sets the header.</summary>
        public StoreSaleHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the lines.</summary>
        public List<StoreSaleLineResult> Lines { get; set; } = [];

        /// <summary>Gets or sets the payments.</summary>
        public List<StoreSalePaymentResult> Payments { get; set; } = [];

        /// <summary>Gets or sets the returns of the sale.</summary>
        public List<StoreSaleReturnResult> Returns { get; set; } = [];
    }

    /// <summary>
    /// The summary cards of a period (ActionId 4).
    /// </summary>
    public class StoreSalesSummaryResult
    {
        /// <summary>Gets or sets the number of sales.</summary>
        public int SalesCount { get; set; }

        /// <summary>Gets or sets the gross sales: the sum of the subtotals.</summary>
        public decimal GrossSales { get; set; }

        /// <summary>Gets or sets the discounts given.</summary>
        public decimal Discounts { get; set; }

        /// <summary>Gets or sets the tax charged.</summary>
        public decimal Tax { get; set; }

        /// <summary>Gets or sets the total of the sales (subtotal minus discounts plus tax).</summary>
        public decimal TotalSales { get; set; }

        /// <summary>Gets or sets the number of returns in the period.</summary>
        public int ReturnsCount { get; set; }

        /// <summary>Gets or sets the value refunded for returns in the period.</summary>
        public decimal ReturnsTotal { get; set; }

        /// <summary>Gets or sets the net sales: the total minus the returns.</summary>
        public decimal NetSales { get; set; }

        /// <summary>Gets or sets the first day of the period.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period.</summary>
        public DateTime DateTo { get; set; }
    }

    /// <summary>
    /// One item offered by the New Sale form (ActionId 5).
    /// </summary>
    public class StoreSaleItemResult
    {
        /// <summary>Gets or sets the item identifier.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the category identifier.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the selling price.</summary>
        public decimal Price { get; set; }

        /// <summary>Gets or sets the quantity available to sell: the physical stock less what open orders have reserved (script 584).</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the unit name, or null.</summary>
        public string? UnitName { get; set; }
    }

    /// <summary>
    /// One member offered by the New Sale form (ActionId 6).
    /// </summary>
    public class StoreSaleMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the member code, or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the full name of the member.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile phone, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the e-mail address, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// The sale options of the caller (ActionId 15): what the New Sale form needs from the settings and from the caller's role.
    /// </summary>
    public class StoreSaleOptionsResult
    {
        /// <summary>Gets or sets the tax rate of the store in percent.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the currency code, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the prefix of the receipt numbers.</summary>
        public string ReceiptPrefix { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the caller may give any discount (Admin or Pastor).</summary>
        public bool CanDiscountAny { get; set; }

        /// <summary>Gets or sets the highest discount in percent the caller may give (100 for Admin and Pastor).</summary>
        public decimal MaxDiscountPercent { get; set; }

        /// <summary>Gets or sets the days after a sale in which a return is accepted, or null for no limit.</summary>
        public int? ReturnPeriodDays { get; set; }

        /// <summary>Gets or sets the name of the store.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the store is enabled.</summary>
        public bool IsEnabled { get; set; }

        /// <summary>Gets or sets the parish-local day today.</summary>
        public DateTime Today { get; set; }
    }
}
