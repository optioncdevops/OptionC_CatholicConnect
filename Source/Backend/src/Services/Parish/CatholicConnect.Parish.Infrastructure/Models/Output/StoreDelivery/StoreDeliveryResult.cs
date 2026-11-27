namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreDelivery
{
    /// <summary>
    /// The columns a delivery zone shows to everyone: the zone, its name, its ZIP prefixes, its flat fee and the free-above amount. The members see the active zones with these columns.
    /// </summary>
    public class StoreDeliveryZoneBaseResult
    {
        /// <summary>Gets or sets the zone identifier.</summary>
        public int ZoneId { get; set; }

        /// <summary>Gets or sets the zone name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the comma-separated ZIP prefixes of the zone (upper case, sorted).</summary>
        public string ZipPrefixes { get; set; } = string.Empty;

        /// <summary>Gets or sets the flat delivery fee of the zone.</summary>
        public decimal Fee { get; set; }

        /// <summary>Gets or sets the item subtotal from which the zone delivers free, or null for never.</summary>
        public decimal? FreeAbove { get; set; }
    }

    /// <summary>
    /// The columns the parish office sees of a delivery zone: the base columns, the active flag and the time of the last change.
    /// </summary>
    public class StoreDeliveryZoneStampResult: StoreDeliveryZoneBaseResult
    {
        /// <summary>Gets or sets a value indicating whether the zone is in use (members can order to it).</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the time the zone was last changed (UTC).</summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// One row of the delivery zones list: the zone and the number of open delivery orders that use it.
    /// </summary>
    public class StoreDeliveryZoneRowResult: StoreDeliveryZoneStampResult
    {
        /// <summary>Gets or sets the number of open delivery orders (New, Confirmed, Packed, Shipped, Out For Delivery, Delivery Failed) of the zone.</summary>
        public int OpenOrders { get; set; }
    }

    /// <summary>
    /// One delivery zone for the edit form.
    /// </summary>
    public class StoreDeliveryZoneResult: StoreDeliveryZoneStampResult
    {
        /// <summary>Gets or sets the time the zone was created (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The outcome row of the save and the delete of a delivery zone (Parish.usp_StoreDelivery_Manage ActionIds 3 and 4): <see cref="StoreOutcomeResult.Result"/> is 1 when done, 0 when the
    /// zone is not found, -11 when a value is out of range, -43 when a ZIP prefix belongs to another zone, -44 when the zone is in use, or -46 when the name is in use.
    /// </summary>
    public class StoreDeliveryZoneOutcomeResult: StoreOutcomeResult
    {
        /// <summary>Gets or sets the zone saved or deleted, or null.</summary>
        public int? ZoneId { get; set; }

        /// <summary>Gets or sets the zone a ZIP prefix conflicts with (a -43 refusal), or null.</summary>
        public int? ConflictZoneId { get; set; }
    }

    /// <summary>
    /// One row of the delivery queue: the order, the recipient with the city and ZIP code only (never the full address), the zone, the money and the shipment.
    /// </summary>
    public class StoreDeliveryRowResult
    {
        /// <summary>Gets or sets the order identifier.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the order number.</summary>
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the order status: 1 to 11.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the recipient.</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Gets or sets the city of the delivery address.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the ZIP code of the delivery address.</summary>
        public string Zip { get; set; } = string.Empty;

        /// <summary>Gets or sets the delivery zone, or null.</summary>
        public int? ZoneId { get; set; }

        /// <summary>Gets or sets the name of the zone, or null.</summary>
        public string? ZoneName { get; set; }

        /// <summary>Gets or sets the total of the order with tax and fee.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the delivery fee of the order.</summary>
        public decimal DeliveryFee { get; set; }

        /// <summary>Gets or sets the currency code of the store, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the number of units ordered.</summary>
        public int UnitCount { get; set; }

        /// <summary>Gets or sets the carrier, or null before shipping.</summary>
        public string? Carrier { get; set; }

        /// <summary>Gets or sets the tracking number, or null.</summary>
        public string? TrackingNumber { get; set; }

        /// <summary>Gets or sets the time the order was placed (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the time the order was shipped (UTC), or null.</summary>
        public DateTime? ShippedAt { get; set; }

        /// <summary>Gets or sets the time the order was delivered (UTC), or null.</summary>
        public DateTime? DeliveredAt { get; set; }
    }

    /// <summary>
    /// The cards of the delivery queue: the number of delivery orders by status and the open ones.
    /// </summary>
    public class StoreDeliveryCardsResult
    {
        /// <summary>Gets or sets the number of delivery orders that are New.</summary>
        public int NewCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders that are Confirmed.</summary>
        public int ConfirmedCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders that are Packed.</summary>
        public int PackedCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders that are Shipped.</summary>
        public int ShippedCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders that are Out For Delivery.</summary>
        public int OutForDeliveryCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders that are Delivered.</summary>
        public int DeliveredCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders whose delivery failed.</summary>
        public int DeliveryFailedCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders returned to the parish.</summary>
        public int ReturnedCount { get; set; }

        /// <summary>Gets or sets the number of delivery orders that are Cancelled.</summary>
        public int CancelledCount { get; set; }

        /// <summary>Gets or sets the number of open delivery orders (New, Confirmed, Packed, Shipped, Out For Delivery and Delivery Failed).</summary>
        public int OpenCount { get; set; }
    }

    /// <summary>
    /// One page of the delivery queue with its total count and the cards.
    /// </summary>
    public class StoreDeliveryQueueResult: PagedResult<StoreDeliveryRowResult>
    {
        /// <summary>Gets or sets the cards of the queue (counted over all the delivery orders of the parish, not only the page).</summary>
        public StoreDeliveryCardsResult Cards { get; set; } = new();
    }

    /// <summary>
    /// The delivery block of an order: the recipient, the address, the instructions and the shipment. The member reads it for their own order; it holds no staff note.
    /// </summary>
    public class StoreDeliveryAddressResult
    {
        /// <summary>Gets or sets the name of the recipient.</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number of the delivery (personal data, never logged).</summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state.</summary>
        public string State { get; set; } = string.Empty;

        /// <summary>Gets or sets the ZIP code.</summary>
        public string Zip { get; set; } = string.Empty;

        /// <summary>Gets or sets the delivery instructions of the member, or null.</summary>
        public string? Instructions { get; set; }

        /// <summary>Gets or sets the carrier, or null before shipping.</summary>
        public string? Carrier { get; set; }

        /// <summary>Gets or sets the tracking number, or null.</summary>
        public string? TrackingNumber { get; set; }

        /// <summary>Gets or sets the time the order was shipped (UTC), or null.</summary>
        public DateTime? ShippedAt { get; set; }

        /// <summary>Gets or sets the time the order was delivered (UTC), or null.</summary>
        public DateTime? DeliveredAt { get; set; }
    }

    /// <summary>
    /// The header of a delivery order for the parish office: the order, the member, the money, the full address and the shipment, with the failure reason of a failed delivery.
    /// </summary>
    public class StoreDeliveryHeaderResult: StoreDeliveryAddressResult
    {
        /// <summary>Gets or sets the order identifier.</summary>
        public long OrderId { get; set; }

        /// <summary>Gets or sets the order number.</summary>
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the order status: 1 to 11.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the name of the status.</summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member who placed the order.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the full name of the member.</summary>
        public string MemberName { get; set; } = string.Empty;

        /// <summary>Gets or sets the subtotal before tax.</summary>
        public decimal Subtotal { get; set; }

        /// <summary>Gets or sets the tax rate in percent saved with the order.</summary>
        public decimal TaxRate { get; set; }

        /// <summary>Gets or sets the tax of the order.</summary>
        public decimal TaxAmount { get; set; }

        /// <summary>Gets or sets the delivery fee of the order.</summary>
        public decimal DeliveryFee { get; set; }

        /// <summary>Gets or sets the total of the order with tax and fee.</summary>
        public decimal Total { get; set; }

        /// <summary>Gets or sets the currency code of the store, or null.</summary>
        public string? Currency { get; set; }

        /// <summary>Gets or sets the note of the member, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the end of the hold of the stock (UTC).</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>Gets or sets the delivery zone, or null.</summary>
        public int? ZoneId { get; set; }

        /// <summary>Gets or sets the name of the zone, or null.</summary>
        public string? ZoneName { get; set; }

        /// <summary>Gets or sets the reason of the last failed delivery (staff only), or null.</summary>
        public string? FailureReason { get; set; }

        /// <summary>Gets or sets the sale created at the hand-over, or null.</summary>
        public long? SaleId { get; set; }

        /// <summary>Gets or sets the receipt number of that sale, or null.</summary>
        public string? ReceiptNumber { get; set; }

        /// <summary>Gets or sets the time the order was placed (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the time the order was last changed (UTC).</summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// One delivery order for the parish office: the header with the address, the lines and the delivery history.
    /// </summary>
    public class StoreDeliveryDetailResult
    {
        /// <summary>Gets or sets the header.</summary>
        public StoreDeliveryHeaderResult Header { get; set; } = new();

        /// <summary>Gets or sets the lines of the order.</summary>
        public List<StoreOrderLineResult> Lines { get; set; } = [];

        /// <summary>Gets or sets the delivery history, oldest first, with the staff notes.</summary>
        public List<StoreOrderOfficeHistoryResult> History { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of a delivery step (Parish.usp_StoreDelivery_Manage ActionIds 7 to 9 and 11): <see cref="StoreOutcomeResult.Result"/> is 1 when done, 0 when the order is not a delivery
    /// order of the parish, or a refusal code. The member is returned so the service can tell the member.
    /// </summary>
    public class StoreDeliveryStepOutcomeResult: StoreOrderChangeOutcomeResult
    {
        /// <summary>Gets or sets the item a stock refusal of the shipping is about (-34), or null.</summary>
        public int? FailedItemId { get; set; }
    }

    /// <summary>
    /// The outcome row of the hand-over of a delivery order (Parish.usp_StoreDelivery_Manage ActionId 10): the receipt like the completion of a pickup order, and the member to tell.
    /// </summary>
    public class StoreDeliveryDeliveredOutcomeResult: StoreOrderCompleteOutcomeResult
    {
        /// <summary>Gets or sets the member who placed the order, or null.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the sign-in user of that member, or null when the member has none.</summary>
        public int? MemberUserId { get; set; }

        /// <summary>Gets or sets the status the order has now (9), or null.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The outcome row of the return of a delivery order to the parish (Parish.usp_StoreDelivery_Manage ActionId 12): the units put back in stock and the units written off as damaged.
    /// </summary>
    public class StoreDeliveryReturnOutcomeResult: StoreOrderChangeOutcomeResult
    {
        /// <summary>Gets or sets the units put back in stock.</summary>
        public int RestockedUnits { get; set; }

        /// <summary>Gets or sets the units of the damaged items, which were not put back.</summary>
        public int DamagedUnits { get; set; }
    }

    /// <summary>
    /// The totals of the delivery report (result set 1 of Parish.usp_StoreDelivery_Report).
    /// </summary>
    public class StoreDeliveryReportTotalsResult
    {
        /// <summary>Gets or sets the delivery orders placed in the range.</summary>
        public int OrdersCount { get; set; }

        /// <summary>Gets or sets the orders still on their way (new, confirmed, packed, awaiting payment, shipped, out for delivery).</summary>
        public int OpenCount { get; set; }

        /// <summary>Gets or sets the delivered orders.</summary>
        public int DeliveredCount { get; set; }

        /// <summary>Gets or sets the orders whose delivery failed.</summary>
        public int FailedCount { get; set; }

        /// <summary>Gets or sets the orders returned to the parish.</summary>
        public int ReturnedCount { get; set; }

        /// <summary>Gets or sets the cancelled orders.</summary>
        public int CancelledCount { get; set; }

        /// <summary>Gets or sets the totals of the delivered orders.</summary>
        public decimal DeliveredAmount { get; set; }

        /// <summary>Gets or sets the delivery fees of the delivered orders.</summary>
        public decimal DeliveryFeeAmount { get; set; }

        /// <summary>Gets or sets the average hours from shipping to delivery of the delivered orders, or null when there is none.</summary>
        public decimal? AverageHoursToDeliver { get; set; }

        /// <summary>Gets or sets the first day of the range.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the range.</summary>
        public DateTime DateTo { get; set; }
    }

    /// <summary>
    /// One zone of the delivery report (result set 2).
    /// </summary>
    public class StoreDeliveryReportZoneResult
    {
        /// <summary>Gets or sets the zone, or null for an order without a zone.</summary>
        public int? ZoneId { get; set; }

        /// <summary>Gets or sets the zone name.</summary>
        public string ZoneName { get; set; } = string.Empty;

        /// <summary>Gets or sets the delivery orders of the zone.</summary>
        public int OrdersCount { get; set; }

        /// <summary>Gets or sets the delivered orders of the zone.</summary>
        public int DeliveredCount { get; set; }

        /// <summary>Gets or sets the failed deliveries of the zone.</summary>
        public int FailedCount { get; set; }

        /// <summary>Gets or sets the orders of the zone returned to the parish.</summary>
        public int ReturnedCount { get; set; }

        /// <summary>Gets or sets the delivery fees of the delivered orders of the zone.</summary>
        public decimal DeliveryFeeAmount { get; set; }
    }

    /// <summary>
    /// One carrier of the delivery report (result set 3).
    /// </summary>
    public class StoreDeliveryReportCarrierResult
    {
        /// <summary>Gets or sets the carrier, or null while none is set.</summary>
        public string? Carrier { get; set; }

        /// <summary>Gets or sets the orders shipped with the carrier.</summary>
        public int ShippedCount { get; set; }

        /// <summary>Gets or sets the orders the carrier delivered.</summary>
        public int DeliveredCount { get; set; }

        /// <summary>Gets or sets the failed deliveries of the carrier.</summary>
        public int FailedCount { get; set; }
    }

    /// <summary>
    /// The delivery report: the totals, the figures by zone and by carrier.
    /// </summary>
    public class StoreDeliveryReportResult
    {
        /// <summary>Gets or sets the totals.</summary>
        public StoreDeliveryReportTotalsResult Totals { get; set; } = new();

        /// <summary>Gets or sets the figures by zone, the busiest first.</summary>
        public List<StoreDeliveryReportZoneResult> Zones { get; set; } = [];

        /// <summary>Gets or sets the figures by carrier, the busiest first.</summary>
        public List<StoreDeliveryReportCarrierResult> Carriers { get; set; } = [];
    }
}
