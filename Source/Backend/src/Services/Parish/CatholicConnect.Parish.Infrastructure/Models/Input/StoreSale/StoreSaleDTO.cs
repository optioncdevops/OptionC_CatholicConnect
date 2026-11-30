namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreSale
{
    /// <summary>
    /// One line of a sale: the item and the quantity. The price is the current price of the item on the server, never a value of the request.
    /// </summary>
    public class StoreSaleLineDTO
    {
        /// <summary>Gets or sets the item sold (required).</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the quantity sold, 1 to 99,999.</summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// One payment of a sale: the method, the amount received and an optional reference.
    /// </summary>
    public class StoreSalePaymentDTO
    {
        /// <summary>Gets or sets the method: 1 Cash, 2 Card, 3 Check, 4 Other.</summary>
        public byte Method { get; set; }

        /// <summary>Gets or sets the amount received, above 0 (for Cash it may be more than the total: the change is given back).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the reference (a check number or a terminal approval code, at most 50 characters), or null; a card number is refused.</summary>
        public string? Reference { get; set; }
    }

    /// <summary>
    /// The fields every sale-family submission sends: the key of the submission (a repeated key answers the first result) and the notes. The parish and the user are the token's.
    /// </summary>
    public class StoreSaleBaseDTO
    {
        /// <summary>Gets or sets the notes, at most 500 characters, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the key of this submission (required, at most 64 characters of letters, digits, hyphens and underscores; the client sends a new one for each submission).</summary>
        public string? IdempotencyKey { get; set; }
    }

    /// <summary>
    /// Input DTO of a new sale: the customer, the discount, the lines and the payments. Bound from the JSON body of StoreSaleController.SaveSale.
    /// </summary>
    public class StoreSaleDTO: StoreSaleBaseDTO
    {
        /// <summary>Gets or sets the member who buys, or null for a walk-in customer.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the name of a walk-in customer (at most 150 characters), or null.</summary>
        public string? CustomerName { get; set; }

        /// <summary>Gets or sets the discount type: 1 percent of the subtotal, 2 amount; null for no discount.</summary>
        public byte? DiscountType { get; set; }

        /// <summary>Gets or sets the discount value (the percent or the amount), or null for no discount.</summary>
        public decimal? DiscountValue { get; set; }

        /// <summary>Gets or sets the lines of the sale (one to 100 different items).</summary>
        public List<StoreSaleLineDTO> Lines { get; set; } = [];

        /// <summary>Gets or sets the payments of the sale (each method at most once).</summary>
        public List<StoreSalePaymentDTO> Payments { get; set; } = [];
    }

    /// <summary>
    /// Query of the sales history: the shared paging, search (the receipt number or the customer name starts with the text) and sort (date, the default and newest first, receipt,
    /// total or customer), and the filters. Bound from the query string of StoreSaleController.GetSales and ExportSales.
    /// </summary>
    public class StoreSaleQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the history (parish-local), or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the history (parish-local), or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the payment method the history is filtered by (1 to 4), or null.</summary>
        public byte? PaymentMethod { get; set; }

        /// <summary>Gets or sets the sale status the history is filtered by (1 Completed, 2 Partially Returned, 3 Fully Returned), or null.</summary>
        public byte? SaleStatus { get; set; }

        /// <summary>Gets or sets the member the history is filtered by, or null.</summary>
        public int? MemberId { get; set; }
    }

    /// <summary>
    /// A period of parish-local days: the sales summary, the payment summary report and its export. By default this month up to today.
    /// </summary>
    public class StoreSalesPeriodQueryDTO
    {
        /// <summary>Gets or sets the first day of the period, or null for the first day of the month of DateTo.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the period, or null for today.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Query of the items offered by the New Sale form: the sellable items (not archived, with a price), at most 30. Bound from the query string of StoreSaleController.SearchSaleItems.
    /// </summary>
    public class StoreSaleItemQueryDTO
    {
        /// <summary>Gets or sets the text the item name contains or the item code starts with, or null.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the category the items are filtered by, or null.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// Query of the members offered by the New Sale form: at most 20 members of the parish. Bound from the query string of StoreSaleController.SearchSaleMembers.
    /// </summary>
    public class StoreSaleMemberQueryDTO
    {
        /// <summary>Gets or sets the text the name, phone or e-mail address starts with, or null.</summary>
        public string? Search { get; set; }
    }

    /// <summary>
    /// How one sale is found: by its identifier or by its receipt number (one of the two is required). Bound from the query string of StoreSaleController.GetSale and
    /// StoreReturnController.GetSaleForReturn.
    /// </summary>
    public class StoreSaleLookupDTO
    {
        /// <summary>Gets or sets the sale identifier, or null when the receipt number is given.</summary>
        public long? SaleId { get; set; }

        /// <summary>Gets or sets the receipt number (at most 30 characters), or null when the identifier is given.</summary>
        public string? ReceiptNumber { get; set; }
    }
}
