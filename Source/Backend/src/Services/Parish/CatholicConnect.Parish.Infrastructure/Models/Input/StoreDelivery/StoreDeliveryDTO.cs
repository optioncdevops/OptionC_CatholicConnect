namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreDelivery
{
    /// <summary>
    /// The identifier of one delivery zone: the key a zone is read or deleted by. Bound from the query string of StoreDeliveryController.GetDeliveryZone and DeleteDeliveryZone.
    /// </summary>
    public class StoreDeliveryZoneIdDTO
    {
        /// <summary>Gets or sets the zone identifier (required, above 0).</summary>
        public int ZoneId { get; set; }
    }

    /// <summary>
    /// Query of the delivery zones of the parish: the shared paging, search (the zone name starts with the text) and sort (name, the default, or fee) and the active filter. Bound from
    /// the query string of StoreDeliveryController.GetDeliveryZones.
    /// </summary>
    public class StoreDeliveryZoneQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the active filter (true active zones, false inactive zones), or null for both.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The editable columns of a delivery zone: the name, the ZIP prefixes, the flat fee, the free-above amount and the active flag.
    /// </summary>
    public class StoreDeliveryZoneBaseDTO
    {
        /// <summary>Gets or sets the zone name (required, at most 80 characters, unique among the live zones of the parish).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the comma-separated ZIP prefixes (required, 1 to 40 prefixes of 3 to 10 letters, digits or hyphens, at most 200 characters; a prefix belongs to one zone).</summary>
        public string ZipPrefixes { get; set; } = string.Empty;

        /// <summary>Gets or sets the flat delivery fee of the zone (0 to 99,999,999.99; 0 is allowed).</summary>
        public decimal Fee { get; set; }

        /// <summary>Gets or sets the item subtotal from which the zone delivers free (0 to 99,999,999.99), or null for never.</summary>
        public decimal? FreeAbove { get; set; }

        /// <summary>Gets or sets a value indicating whether the zone is in use (members can order to it).</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO of the save of a delivery zone: the editable columns and the zone being changed (null for a new zone). Bound from the JSON body of StoreDeliveryController.SaveDeliveryZone.
    /// </summary>
    public class StoreDeliveryZoneSaveDTO: StoreDeliveryZoneBaseDTO
    {
        /// <summary>Gets or sets the zone changed, or null when a zone is being added.</summary>
        public int? ZoneId { get; set; }
    }

    /// <summary>
    /// Query of the delivery queue: the shared paging, search (an order number starting with O- is searched by number prefix, any other text by recipient name prefix) and sort (date,
    /// the default and newest first, number or status) and the filters. Bound from the query string of StoreDeliveryController.GetDeliveries.
    /// </summary>
    public class StoreDeliveryQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the order status the queue is filtered by (3, 7 to 11, or any of 1 to 11), or null.</summary>
        public byte? OrderStatus { get; set; }

        /// <summary>Gets or sets the delivery zone the queue is filtered by, or null.</summary>
        public int? ZoneId { get; set; }

        /// <summary>Gets or sets the first day of the queue (UTC day of the order date), or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the queue (UTC day of the order date), or null.</summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Input DTO of a delivery step that takes only an optional note: Pack and Out For Delivery. Bound from the JSON body of StoreDeliveryController.PackDelivery and
    /// MarkOutForDelivery.
    /// </summary>
    public class StoreDeliveryStepDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the staff note (at most 300 characters; never shown to the member), or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Input DTO of the shipping of a delivery order: the carrier (required) and the tracking number. Bound from the JSON body of StoreDeliveryController.ShipDelivery.
    /// </summary>
    public class StoreDeliveryShipDTO: StoreDeliveryStepDTO
    {
        /// <summary>Gets or sets the carrier (required, at most 60 characters).</summary>
        public string Carrier { get; set; } = string.Empty;

        /// <summary>Gets or sets the tracking number (at most 80 characters), or null.</summary>
        public string? TrackingNumber { get; set; }
    }

    /// <summary>
    /// Input DTO of the hand-over of a delivery order: the payments received on delivery and the key of the submission, like the completion of a pickup order. The note is the Notes
    /// of the base (at most 300 characters here). Bound from the JSON body of StoreDeliveryController.MarkDelivered.
    /// </summary>
    public class StoreDeliveryDeliveredDTO: StoreOrderCompleteDTO
    {
    }

    /// <summary>
    /// Input DTO of a failed delivery: the reason is required. Bound from the JSON body of StoreDeliveryController.MarkDeliveryFailed.
    /// </summary>
    public class StoreDeliveryFailedDTO: StoreOrderIdDTO
    {
        /// <summary>Gets or sets the reason the delivery failed (required, at most 300 characters; never shown to the member).</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the return of a delivery order to the parish: the items that came back damaged (they are not put back in stock) and the note, which is required when an item is
    /// damaged. Bound from the JSON body of StoreDeliveryController.ReturnDeliveryToParish.
    /// </summary>
    public class StoreDeliveryReturnDTO: StoreDeliveryStepDTO
    {
        /// <summary>Gets or sets the items of the order that came back damaged (each at most once, at most 100), or an empty list.</summary>
        public List<int> DamagedItemIds { get; set; } = [];
    }

    /// <summary>
    /// The delivery address of an order placed for delivery, copied into the order when it is placed. Never logged. Part of <see cref="StoreOrderPlaceDTO"/>.
    /// </summary>
    public class StoreDeliveryAddressDTO
    {
        /// <summary>Gets or sets the name of the person who receives the delivery (required, at most 100 characters).</summary>
        public string RecipientName { get; set; } = string.Empty;

        /// <summary>Gets or sets the phone number (required, 5 to 30 characters of digits and + ( ) . / - and spaces).</summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line (required, at most 120 characters).</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line (at most 120 characters), or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city (required, at most 80 characters).</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state (required, at most 50 characters).</summary>
        public string State { get; set; } = string.Empty;

        /// <summary>Gets or sets the ZIP code (required, 3 to 10 letters, digits, spaces or hyphens).</summary>
        public string Zip { get; set; } = string.Empty;

        /// <summary>Gets or sets the delivery instructions (at most 300 characters), or null.</summary>
        public string? Instructions { get; set; }
    }

    /// <summary>
    /// Query of the delivery fee of the cart of the signed-in member for a ZIP code. Bound from the query string of StoreShopController.GetDeliveryFee.
    /// </summary>
    public class StoreDeliveryFeeQueryDTO
    {
        /// <summary>Gets or sets the ZIP code the fee is asked for (required, 3 to 10 letters, digits, spaces or hyphens).</summary>
        public string Zip { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the delivery report: the days the delivery orders were placed in.
    /// </summary>
    public class StoreDeliveryReportQueryDTO
    {
        /// <summary>Gets or sets the first day (UTC), or null for 29 days before the last day.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day (UTC), or null for the parish-local today.</summary>
        public DateTime? DateTo { get; set; }
    }
}
