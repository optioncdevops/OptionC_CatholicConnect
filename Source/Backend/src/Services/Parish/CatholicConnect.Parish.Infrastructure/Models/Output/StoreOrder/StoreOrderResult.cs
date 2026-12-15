namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreOrder
{
    /// <summary>
    /// The refusals of the order procedures (Parish.usp_StoreShop_Manage and usp_StoreOrder_Manage, script 585) in addition to the codes of <see cref="StoreSaveStatus"/> and
    /// <see cref="StoreSaleStatus"/>: 0 not found, -11 out of range, -13 reason required, -22 payment does not cover the total, -27 payment method not valid, -29 key reused and -30 a
    /// payment reference looks like a card number keep their meaning. The values are fixed once stored in the procedures.
    /// </summary>
    public enum StoreOrderRefusal
    {
        /// <summary>The zone name is used by another live zone of the parish (-46; delivery zone save).</summary>
        ZoneNameExists = -46,

        /// <summary>The payment on delivery is not allowed: until online payment exists it is the only payment of a delivery order (-45; shop place order and delivery fee).</summary>
        CashOnDeliveryNotAllowed = -45,

        /// <summary>The zone is used by an open delivery order and cannot be deleted (-44).</summary>
        ZoneInUse = -44,

        /// <summary>A ZIP prefix already belongs to another zone of the parish (-43; the conflicting zone is answered).</summary>
        ZonePrefixConflict = -43,

        /// <summary>The order is a pickup order and the step is a delivery step (-42).</summary>
        NotADeliveryOrder = -42,

        /// <summary>The order is a delivery order and the step is a pickup step (-41).</summary>
        DeliveryOrderPickupStep = -41,

        /// <summary>No active delivery zone covers the ZIP code (-40).</summary>
        NoZoneForZip = -40,

        /// <summary>Delivery is not enabled: the setting is off, or the store or ordering is off (-39).</summary>
        DeliveryDisabled = -39,

        /// <summary>The order is cancelled or its hold has expired and it cannot be changed this way.</summary>
        OrderClosed = -38,

        /// <summary>The member has as many open orders as the setting allows.</summary>
        TooManyOpenOrders = -37,

        /// <summary>The order cannot move to that status (the move goes backwards, the order is already completed, or it cannot be cancelled by the member any more).</summary>
        StatusMoveInvalid = -36,

        /// <summary>An item of the cart cannot be ordered: not published, no price, archived, or its category is not in use.</summary>
        ItemNotOrderable = -35,

        /// <summary>The available stock (placing an order) or the physical stock (completing it) is not enough for a line.</summary>
        OrderStockShort = -34,

        /// <summary>The cart is empty or has more lines than the setting allows.</summary>
        CartInvalid = -33,

        /// <summary>The signed-in user has no member profile in the parish.</summary>
        NoMemberProfile = -32,

        /// <summary>Ordering is not enabled for the store.</summary>
        OrderingDisabled = -31
    }

    /// <summary>
    /// The columns every order output shows: the order, its number, its status, its total and its dates.
    /// </summary>
    public class StoreOrderBaseResult
    {
        /// <summary>Gets or sets the order identifier.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the order number (for example O-000001).</summary>
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the order status: 1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled, 7 Shipped, 8 Out For Delivery, 9 Delivered, 10 Delivery Failed, 11 Returned To Parish.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the fulfilment type: 1 Pickup, 2 Delivery.</summary>
        public byte FulfilmentType { get; set; }

        /// <summary>Gets or sets the delivery fee of the order (0 for a pickup order).</summary>
        public decimal DeliveryFee { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the total of the order, tax included.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the currency code of the store, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the time the hold of the stock ends (UTC), or null for an order paid online (a paid order has no hold).</summary>
        public DateTime? ExpiresAt { get; set; }

        /// <summary>Gets or sets the time the order was placed (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The columns the order details show: the type, the money, the note, the cancellation and the receipt of a completed order.
    /// </summary>
    public class StoreOrderHeaderResult: StoreOrderBaseResult
    {
        /// <summary>Gets or sets the subtotal before tax.</summary>
        public decimal Subtotal { get; set; }

        /// <summary>Gets or sets the tax rate in percent saved with the order.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the tax of the order.</summary>
        public decimal TaxAmount { get; set; }

        /// <summary>Gets or sets the note of the member, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the reason of the cancellation, or null.</summary>
        public string? CancelReason { get; set; }

        /// <summary>Gets or sets who cancelled the order: 1 the member, 2 the parish office, 3 expired; or null.</summary>
        public byte? CancelSource { get; set; }

        /// <summary>Gets or sets the sale created when the order was completed, or null.</summary>
        public long? SaleId { get; set; }

        /// <summary>Gets or sets the receipt number of that sale, or null.</summary>
        public string? ReceiptNumber { get; set; }

        /// <summary>Gets or sets the time the order was last changed (UTC).</summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>Gets or sets whether the order is a gift for another person.</summary>
        public bool IsGift { get; set; }

        /// <summary>Gets or sets the name of the person the gift is for, or null.</summary>
        public string? GiftRecipientName { get; set; }

        /// <summary>Gets or sets the e-mail address of the person the gift is for, or null.</summary>
        public string? GiftRecipientEmail { get; set; }

        /// <summary>Gets or sets the contact number of the person the gift is for, or null.</summary>
        public string? GiftRecipientPhone { get; set; }

        /// <summary>Gets or sets the gift message, or null.</summary>
        public string? GiftMessage { get; set; }
    }

    /// <summary>
    /// One line of an order with the price and tax saved when the order was placed.
    /// </summary>
    public class StoreOrderLineResult
    {
        /// <summary>Gets or sets the order line identifier.</summary>
        public long OrderLineId { get; set; }

        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name saved with the order.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the item code saved with the order, or null.</summary>
        public string? ItemCode { get; set; }

        /// <summary>Gets or sets the quantity ordered.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the unit price saved with the order.</summary>
        public decimal UnitPrice { get; set; }

        /// <summary>Gets or sets the price of the line before tax.</summary>
        public decimal LineSubtotal { get; set; }

        /// <summary>Gets or sets the tax of the line.</summary>
        public decimal TaxAmount { get; set; }

        /// <summary>Gets or sets the total of the line, tax included.</summary>
        public decimal LineTotal { get; set; }
    }

    /// <summary>
    /// One step of the status history of an order as the member sees it.
    /// </summary>
    public class StoreOrderHistoryResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public long HistoryId { get; set; }

        /// <summary>Gets or sets the status before the step, or null for the first step.</summary>
        public byte? FromStatus { get; set; }

        /// <summary>Gets or sets the status after the step.</summary>
        public byte ToStatus { get; set; }

        /// <summary>Gets or sets the name of the status after the step.</summary>
        public string ToStatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the note of the step, or null.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets the time of the step (UTC).</summary>
        public DateTime ChangedAt { get; set; }
    }

    /// <summary>
    /// One step of the status history of an order as the parish office sees it: the step and who made it.
    /// </summary>
    public class StoreOrderOfficeHistoryResult: StoreOrderHistoryResult
    {
        /// <summary>Gets or sets the user who made the step, or null for the job and the placing of the order.</summary>
        public int? ChangedBy { get; set; }

        /// <summary>Gets or sets the name of that user, or null.</summary>
        public string? ChangedByName { get; set; }
    }

    /// <summary>
    /// One reservation of an order: the stock held for one order line.
    /// </summary>
    public class StoreOrderReservationResult
    {
        /// <summary>Gets or sets the reservation identifier.</summary>
        public long ReservationId { get; set; }

        /// <summary>Gets or sets the order line the stock is held for.</summary>
        public long OrderLineId { get; set; }

        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the quantity held.</summary>
        public int Quantity { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 Released, 3 Fulfilled.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the end of the hold (UTC).</summary>
        public DateTime? ExpiresAt { get; set; }
    }

    /// <summary>
    /// One row of the order queue of the parish office: the order with its member and the number of units.
    /// </summary>
    public class StoreOrderRowResult: StoreOrderBaseResult
    {
        /// <summary>Gets or sets the member who placed the order.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the full name of the member.</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of units ordered.</summary>
        public int UnitCount { get; set; }

        /// <summary>Gets or sets the time the order was last changed (UTC).</summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>Gets or sets the city of a delivery order, or null for a pickup order (the office list shows the city and ZIP code only).</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the ZIP code of a delivery order, or null for a pickup order.</summary>
        public string? Zip { get; set; }

        /// <summary>Gets or sets the payment mode: 1 Pay At Handover, 2 Pay Online.</summary>
        public byte PaymentMode { get; set; }

        /// <summary>Gets or sets the payment status: 0 Not Applicable, 1 Awaiting, 2 Paid, 3 Partially Refunded, 4 Refunded.</summary>
        public byte PaymentStatus { get; set; }

        /// <summary>Gets or sets the time the order was paid online (UTC), or null.</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>Gets or sets the amount paid online (0 when unpaid).</summary>
        public decimal PaidAmount { get; set; }
    }

    /// <summary>
    /// The order header the parish office sees: the order and the contact details of the member.
    /// </summary>
    public class StoreOrderOfficeHeaderResult: StoreOrderHeaderResult
    {
        /// <summary>Gets or sets the member who placed the order.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the full name of the member.</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number of the member, or null.</summary>
        public string? MemberPhone { get; set; }

        /// <summary>Gets or sets the e-mail address of the member, or null.</summary>
        public string? MemberEmail { get; set; }

        /// <summary>Gets or sets the name of the user who last changed the order, or null.</summary>
        public string? UpdatedByName { get; set; }

        /// <summary>Gets or sets the city of a delivery order, or null for a pickup order (the full address is read in the delivery detail).</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the ZIP code of a delivery order, or null for a pickup order.</summary>
        public string? Zip { get; set; }

        /// <summary>Gets or sets the payment mode: 1 Pay At Handover, 2 Pay Online.</summary>
        public byte PaymentMode { get; set; }

        /// <summary>Gets or sets the payment status: 0 Not Applicable, 1 Awaiting, 2 Paid, 3 Partially Refunded, 4 Refunded.</summary>
        public byte PaymentStatus { get; set; }

        /// <summary>Gets or sets the time the order was paid online (UTC), or null.</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>Gets or sets the amount paid online (0 when unpaid).</summary>
        public decimal PaidAmount { get; set; }

        /// <summary>Gets or sets the amount refunded so far.</summary>
        public decimal RefundedAmount { get; set; }

        /// <summary>Gets or sets a value indicating whether a refund of the order is pending.</summary>
        public bool RefundPending { get; set; }

        /// <summary>Gets or sets the number of payment attempts of the order.</summary>
        public int AttemptCount { get; set; }

        /// <summary>Gets or sets the latest payment attempt that is the order's own (to open the payment detail), or null.</summary>
        public int? PaymentAttemptId { get; set; }
    }

    /// <summary>
    /// One order for the parish office: the header with the member, the lines, the status history and the reservations.
    /// </summary>
    public class StoreOrderDetailResult
    {
        /// <summary>Gets or sets the header.</summary>
        public StoreOrderOfficeHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the lines.</summary>
        public List<StoreOrderLineResult> Lines { get; set; } = [];

        /// <summary>Gets or sets the status history, oldest first.</summary>
        public List<StoreOrderOfficeHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the reservations of the order.</summary>
        public List<StoreOrderReservationResult> Reservations { get; set; } = [];
    }

    /// <summary>
    /// The cards of the order queue.
    /// </summary>
    public class StoreOrderSummaryResult
    {
        /// <summary>Gets or sets the number of orders that are New.</summary>
        public int NewCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Confirmed.</summary>
        public int ConfirmedCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Packed.</summary>
        public int PackedCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Ready For Pickup.</summary>
        public int ReadyCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Completed.</summary>
        public int CompletedCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Cancelled.</summary>
        public int CancelledCount { get; set; }

        /// <summary>Gets or sets the number of open orders (New, Confirmed, Packed and Ready For Pickup).</summary>
        public int OpenCount { get; set; }

        /// <summary>Gets or sets the number of open orders whose hold ends within 24 hours.</summary>
        public int ExpiringSoonCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Shipped.</summary>
        public int ShippedCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Out For Delivery.</summary>
        public int OutForDeliveryCount { get; set; }

        /// <summary>Gets or sets the number of orders that are Delivered.</summary>
        public int DeliveredCount { get; set; }

        /// <summary>Gets or sets the number of orders whose delivery failed.</summary>
        public int DeliveryFailedCount { get; set; }

        /// <summary>Gets or sets the number of orders that were returned to the parish.</summary>
        public int ReturnedCount { get; set; }
    }

    /// <summary>
    /// The outcome row of a change of an order by the parish office (Parish.usp_StoreOrder_Manage ActionIds 4 and 6): <see cref="StoreOutcomeResult.Result"/> is 1 when done, 0 when the
    /// order is not found, or a refusal code. The member is returned so the service can tell the member.
    /// </summary>
    public class StoreOrderChangeOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the order changed, or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the order number, or null.</summary>
        public string? OrderNumber { get; set; }

        /// <summary>Gets or sets the member who placed the order, or null.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the sign-in user of that member, or null when the member has none.</summary>
        public int? MemberUserId { get; set; }

        /// <summary>Gets or sets the status the order has now (a status change only), or null.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The outcome row of the extension of a hold (Parish.usp_StoreOrder_Manage ActionId 7).
    /// </summary>
    public class StoreOrderExtendOutcomeResult: StoreOrderChangeOutcomeResult
    {
        /// <summary>Gets or sets the new end of the hold (UTC), or null when nothing was extended.</summary>
        public DateTime? ExpiresAt { get; set; }
    }

    /// <summary>
    /// The outcome row of the completion of an order (Parish.usp_StoreOrder_Manage ActionId 5): <see cref="StoreOutcomeResult.Result"/> is 1 when done (also for a repeated
    /// submission), 0 when the order is not found, or a refusal code.
    /// </summary>
    public class StoreOrderCompleteOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the order completed, or null.</summary>
        public long? OrderId { get; set; }

        /// <summary>Gets or sets the sale (the receipt) created, or null.</summary>
        public long? SaleId { get; set; }

        /// <summary>Gets or sets the receipt number, or null.</summary>
        public string? ReceiptNumber { get; set; }

        /// <summary>Gets or sets the total of the order, or null.</summary>
        public decimal? Total { get; set; }

        /// <summary>Gets or sets the change to give back to the member, or null.</summary>
        public decimal? ChangeDue { get; set; }

        /// <summary>Gets or sets a value indicating whether the key of the submission had already been saved (nothing was saved again).</summary>
        public bool Replayed { get; set; }

        /// <summary>Gets or sets the item a stock refusal is about, or null.</summary>
        public int? FailedItemId { get; set; }

        /// <summary>Gets or sets the order number, or null.</summary>
        public string? OrderNumber { get; set; }
    }

    /// <summary>
    /// One order closed by the expiry job.
    /// </summary>
    public class StoreExpiredOrderResult
    {
        /// <summary>Gets or sets the order that expired.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the parish of the order.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the member who placed the order.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the sign-in user of that member, or null when the member has none.</summary>
        public int? MemberUserId { get; set; }

        /// <summary>Gets or sets the order number.</summary>
        public string OrderNumber { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of the expiry job (Parish.usp_StoreOrder_Manage ActionId 10): the number of orders closed and the orders themselves.
    /// </summary>
    public class StoreOrderExpireResult
    {
        /// <summary>Gets or sets the number of orders expired by the call.</summary>
        public int Expired { get; set; }

        /// <summary>Gets or sets the orders expired by the call.</summary>
        public List<StoreExpiredOrderResult> Orders { get; set; } = [];
    }
}
