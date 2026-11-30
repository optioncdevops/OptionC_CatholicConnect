namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreOrderSetting
{
    /// <summary>
    /// The order settings of the parish (Parish.StoreOrderSetting); a parish that never saved them gets the defaults: ordering off, 48 hours, 5 open orders, 30 lines.
    /// </summary>
    public class StoreOrderSettingResult
    {
        /// <summary>Gets or sets a value indicating whether members may place orders.</summary>
        public bool OrderingEnabled { get; set; }

        /// <summary>Gets or sets the hours an order is held before it expires.</summary>
        public int ReservationHours { get; set; }

        /// <summary>Gets or sets the most open orders a member may have at once.</summary>
        public int MaxOpenOrdersPerMember { get; set; }

        /// <summary>Gets or sets the most lines an order may have.</summary>
        public int MaxLinesPerOrder { get; set; }

        /// <summary>Gets or sets the pickup instructions shown to members, or null.</summary>
        public string? PickupInstructions { get; set; }

        /// <summary>Gets or sets a value indicating whether delivery is on (default off).</summary>
        public bool DeliveryEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the payment on delivery is allowed (default off).</summary>
        public bool AllowCashOnDelivery { get; set; }

        /// <summary>Gets or sets the delivery note shown to members, or null.</summary>
        public string? DeliveryNote { get; set; }

        /// <summary>Gets or sets the time the settings were last saved (UTC), or null when they never were.</summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
