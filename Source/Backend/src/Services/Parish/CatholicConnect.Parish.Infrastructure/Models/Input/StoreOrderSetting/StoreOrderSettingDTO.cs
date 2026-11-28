namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreOrderSetting
{
    /// <summary>
    /// Input DTO of the order settings of the Virtual Store: whether members may order, how long an order is held, the limits per member and order, and the pickup instructions.
    /// Bound from the JSON body of StoreOrderSettingController.SaveOrderSettings.
    /// </summary>
    public class StoreOrderSettingDTO
    {
        /// <summary>Gets or sets a value indicating whether members may place orders (default off: every member write is refused while it is off).</summary>
        public bool OrderingEnabled { get; set; }

        /// <summary>Gets or sets the hours an order is held before it expires, 1 to 720.</summary>
        public int ReservationHours { get; set; }

        /// <summary>Gets or sets the most open orders a member may have at once, 1 to 50.</summary>
        public int MaxOpenOrdersPerMember { get; set; }

        /// <summary>Gets or sets the most lines an order may have, 1 to 100.</summary>
        public int MaxLinesPerOrder { get; set; }

        /// <summary>Gets or sets the pickup instructions shown to members (at most 500 characters), or null.</summary>
        public string? PickupInstructions { get; set; }

        /// <summary>Gets or sets a value indicating whether delivery is on (Phase E), or null to leave the delivery setting untouched (the existing call keeps working).</summary>
        public bool? DeliveryEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the payment on delivery is allowed; required when <see cref="DeliveryEnabled"/> is given.</summary>
        public bool? AllowCashOnDelivery { get; set; }

        /// <summary>Gets or sets the delivery note shown to members (at most 500 characters), or null to clear it; used only when <see cref="DeliveryEnabled"/> is given.</summary>
        public string? DeliveryNote { get; set; }
    }
}
