namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreShop
{
    /// <summary>
    /// What the shop pages need to know about the store and the signed-in member (Parish.usp_StoreShop_Manage ActionId 1).
    /// </summary>
    public class StoreShopOptionsResult
    {
        /// <summary>Gets or sets a value indicating whether members may place orders (the store is enabled and ordering is on).</summary>
        public bool OrderingEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in user has a member profile in the parish.</summary>
        public bool HasMemberProfile { get; set; }

        /// <summary>Gets or sets the hours an order is held before it expires.</summary>
        public int ReservationHours { get; set; }

        /// <summary>Gets or sets the pickup instructions, or null.</summary>
        public string? PickupInstructions { get; set; }

        /// <summary>Gets or sets the most open orders a member may have at once.</summary>
        public int MaxOpenOrders { get; set; }

        /// <summary>Gets or sets the most lines an order may have.</summary>
        public int MaxLinesPerOrder { get; set; }

        /// <summary>Gets or sets the tax rate of the store in percent.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the currency code of the store, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the name of the store.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of lines in the cart of the member.</summary>
        public int CartLineCount { get; set; }

        /// <summary>Gets or sets the number of open orders the member has.</summary>
        public int OpenOrders { get; set; }

        /// <summary>Gets or sets a value indicating whether the member can choose delivery (the store is enabled, ordering is on and delivery is on).</summary>
        public bool DeliveryEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the payment on delivery is allowed (the only payment until online payment exists).</summary>
        public bool AllowCashOnDelivery { get; set; }

        /// <summary>Gets or sets the delivery note of the parish shown to members, or null.</summary>
        public string? DeliveryNote { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may pay an order online now (shop action 14, from the payment settings and the merchant account).</summary>
        public bool OnlinePaymentAvailable { get; set; }

        /// <summary>Gets or sets a value indicating whether a pickup order may still be paid at pickup.</summary>
        public bool AllowPayAtPickup { get; set; } = true;

        /// <summary>Gets or sets the minutes an unpaid online order is held.</summary>
        public int PaymentHoldMinutes { get; set; }
    }

    /// <summary>
    /// The delivery fee of the cart of the signed-in member for a ZIP code (Parish.usp_StoreShop_Manage ActionId 12): <see cref="StoreOutcomeResult.Result"/> is 1 when the fee is
    /// known, or a refusal code (-31, -32, -39, -45, -11 or -40); every other column is null unless the result is 1.
    /// </summary>
    public class StoreDeliveryFeeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the zone that covers the ZIP code, or null.</summary>
        public int? ZoneId { get; set; }

        /// <summary>Gets or sets the name of that zone, or null.</summary>
        public string? ZoneName { get; set; }

        /// <summary>Gets or sets the flat fee of the zone, or null.</summary>
        public decimal? ZoneFee { get; set; }

        /// <summary>Gets or sets the item subtotal from which the zone delivers free, or null.</summary>
        public decimal? FreeAbove { get; set; }

        /// <summary>Gets or sets the fee the cart would pay (0 when the subtotal reaches the free-above amount), or null.</summary>
        public decimal? DeliveryFee { get; set; }

        /// <summary>Gets or sets a value indicating whether the fee is 0 although the fee of the zone is above 0, or null.</summary>
        public bool? IsFree { get; set; }

        /// <summary>Gets or sets the item subtotal of the cart before tax, or null.</summary>
        public decimal? Subtotal { get; set; }

        /// <summary>Gets or sets the tax of the cart (the fee is not taxed), or null.</summary>
        public decimal? TaxAmount { get; set; }

        /// <summary>Gets or sets the total of the cart with tax and fee, or null.</summary>
        public decimal? Total { get; set; }
    }

    /// <summary>
    /// One line of the cart of the signed-in member with the current price and the stock that can be ordered.
    /// </summary>
    public class StoreCartLineResult
    {
        /// <summary>Gets or sets the cart line identifier.</summary>
        public long CartLineId { get; set; }

        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item code, or null.</summary>
        public string? ItemCode { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the unit name, or null.</summary>
        public string? UnitName { get; set; }

        /// <summary>Gets or sets the quantity in the cart.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the current price of the item (0 when it has none).</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Gets or sets the quantity that can be ordered now (the stock less the reservations).</summary>
        public int Available { get; set; }

        /// <summary>Gets or sets a value indicating whether the item can be ordered now.</summary>
        public bool IsOrderable { get; set; }

        /// <summary>Gets or sets the problem of the line: 0 none, 1 the item cannot be ordered, 2 there is not enough available stock.</summary>
        public byte Problem { get; set; }

        /// <summary>Gets or sets the price of the line before tax.</summary>
        public decimal LineSubtotal { get; set; }
    }

    /// <summary>
    /// The totals of the cart of the signed-in member; they count the orderable lines.
    /// </summary>
    public class StoreCartTotalsResult
    {
        /// <summary>Gets or sets the subtotal before tax.</summary>
        public decimal Subtotal { get; set; }

        /// <summary>Gets or sets the tax rate in percent.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the tax.</summary>
        public decimal TaxAmount { get; set; }

        /// <summary>Gets or sets the total, tax included.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the number of lines in the cart.</summary>
        public int LineCount { get; set; }

        /// <summary>Gets or sets the number of lines that have a problem.</summary>
        public int ProblemCount { get; set; }
    }

    /// <summary>
    /// The cart of the signed-in member: the lines and the totals.
    /// </summary>
    public class StoreCartResult
    {
        /// <summary>Gets or sets the lines.</summary>
        public List<StoreCartLineResult> Lines { get; set; } = [];

        /// <summary>Gets or sets the totals.</summary>
        public StoreCartTotalsResult Totals { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of a cart change (Parish.usp_StoreShop_Manage ActionIds 3 and 4): <see cref="StoreOutcomeResult.Result"/> is 1 when done, 0 when the item is not found, or a
    /// refusal code.
    /// </summary>
    public class StoreCartOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the number of lines the cart has now (a cart line save only).</summary>
        public int LineCount { get; set; }
    }

    /// <summary>
    /// The outcome row of the placing of an order (Parish.usp_StoreShop_Manage ActionId 5): <see cref="StoreOutcomeResult.Result"/> is 1 when done (also for a repeated submission),
    /// or a refusal code.
    /// </summary>
    public class StoreOrderPlaceOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the order placed (the first order of a repeated submission), or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the order number, or null.</summary>
        public string? OrderNumber { get; set; }

        /// <summary>Gets or sets the total of the order, or null.</summary>
        public decimal? Total { get; set; }

        /// <summary>Gets or sets the end of the hold (UTC), or null.</summary>
        public DateTime? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the key of the submission had already been saved (nothing was saved again).</summary>
        public bool Replayed { get; set; }

        /// <summary>Gets or sets the item a stock or item refusal is about, or null.</summary>
        public int? FailedItemId { get; set; }
    }

    /// <summary>
    /// One row of the orders of the signed-in member: the order, the number of units and the receipt of a completed order.
    /// </summary>
    public class StoreMyOrderRowResult: StoreOrderBaseResult
    {
        /// <summary>Gets or sets the number of units ordered.</summary>
        public int UnitCount { get; set; }

        /// <summary>Gets or sets the sale created when the order was completed, or null.</summary>
        public long? SaleId { get; set; }

        /// <summary>Gets or sets the payment mode: 1 Pay At Handover, 2 Pay Online.</summary>
        public byte PaymentMode { get; set; }

        /// <summary>Gets or sets the payment status: 0 Not Applicable, 1 Awaiting, 2 Paid, 3 Partially Refunded, 4 Refunded.</summary>
        public byte PaymentStatus { get; set; }

        /// <summary>Gets or sets the time the order was paid online (UTC), or null.</summary>
        public DateTime? PaidAt { get; set; }
    }

    /// <summary>
    /// The header of an order of the signed-in member: the order, the store, the pickup instructions and whether the member may still cancel it.
    /// </summary>
    public class StoreMyOrderHeaderResult: StoreOrderHeaderResult
    {
        /// <summary>Gets or sets the name of the store.</summary>
        public string StoreName { get; set; } = string.Empty;

        /// <summary>Gets or sets the pickup instructions of the store, or null.</summary>
        public string? PickupInstructions { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may still cancel the order (it is New or Confirmed).</summary>
        public bool CanCancel { get; set; }

        /// <summary>Gets or sets the name of the delivery zone of a delivery order, or null.</summary>
        public string? ZoneName { get; set; }

        /// <summary>Gets or sets the payment mode: 1 Pay At Handover, 2 Pay Online.</summary>
        public byte PaymentMode { get; set; }

        /// <summary>Gets or sets the payment status: 0 Not Applicable, 1 Awaiting, 2 Paid, 3 Partially Refunded, 4 Refunded.</summary>
        public byte PaymentStatus { get; set; }

        /// <summary>Gets or sets the time the order was paid online (UTC), or null.</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>Gets or sets the end of the hold of an unpaid online order (UTC), or null.</summary>
        public DateTime? HoldEndsAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may start another payment.</summary>
        public bool CanRetry { get; set; }

        /// <summary>Gets or sets the number of payment attempts of the order.</summary>
        public int AttemptCount { get; set; }

        /// <summary>Gets or sets a value indicating whether a refund of the order is pending.</summary>
        public bool RefundPending { get; set; }
    }

    /// <summary>
    /// One order of the signed-in member: the header, the lines and the status history.
    /// </summary>
    public class StoreMyOrderDetailResult
    {
        /// <summary>Gets or sets the header.</summary>
        public StoreMyOrderHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the lines.</summary>
        public List<StoreOrderLineResult> Lines { get; set; } = [];

        /// <summary>Gets or sets the status history, oldest first.</summary>
        public List<StoreOrderHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the member's own delivery block (address, carrier, tracking number, dates; no staff notes), or null for a pickup order.</summary>
        public StoreDeliveryAddressResult? Delivery { get; set; }
    }

    /// <summary>
    /// One row of the receipts of the signed-in member: a sale of which the member is the buyer.
    /// </summary>
    public class StoreMyReceiptRowResult
    {
        /// <summary>Gets or sets the sale identifier.</summary>
        public long SaleId { get; set; }

        /// <summary>Gets or sets the receipt number.</summary>
        public string ReceiptNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish-local day of the sale.</summary>
        public DateTime SaleDate { get; set; }

        /// <summary>Gets or sets the total of the sale.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the currency code of the sale, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the sale status: 1 Completed, 2 Partially Returned, 3 Fully Returned.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the order the sale came from, or null for a sale made at the counter.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the number of that order, or null.</summary>
        public string? OrderNumber { get; set; }

        /// <summary>Gets or sets the number of units sold.</summary>
        public int ItemCount { get; set; }

        /// <summary>Gets or sets the time the sale was made (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }
}
