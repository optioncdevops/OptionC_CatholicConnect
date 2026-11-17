namespace CatholicConnect.Event.Infrastructure.Models.Output.InKindItem
{
    /// <summary>
    /// One in-kind gift item of an event; the received quantity and the gift count are computed by the procedure from the item's donor gifts.
    /// </summary>
    public class InKindItemResult
    {
        /// <summary>
        /// Gets or sets the item identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the item name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the required quantity, 0 for no fixed target.
        /// </summary>
        public int RequiredQuantity { get; set; }

        /// <summary>
        /// Gets or sets the quantity received: the sum of the quantities of the item's gifts.
        /// </summary>
        public long ReceivedQuantity { get; set; }

        /// <summary>
        /// Gets or sets the number of gifts of the item.
        /// </summary>
        public int GiftCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item is active (an inactive item takes no new gift).
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The in-kind items of an event (at most 200, by name) with the event header and the counts.
    /// </summary>
    public class InKindItemListResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the In-Kind Gifts module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the number of items of the event.
        /// </summary>
        public int ItemCount { get; set; }

        /// <summary>
        /// Gets or sets the quantity received over every item of the event.
        /// </summary>
        public long TotalReceived { get; set; }

        /// <summary>
        /// Gets or sets the items.
        /// </summary>
        public List<InKindItemResult> Items { get; set; } = [];
    }

    /// <summary>
    /// One in-kind item with the event header (the edit form).
    /// </summary>
    public class InKindItemFormResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the In-Kind Gifts module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the item, or null when it is not of the event.
        /// </summary>
        public InKindItemResult? Item { get; set; }
    }

    /// <summary>
    /// One donor gift of an in-kind item.
    /// </summary>
    public class InKindGiftResult
    {
        /// <summary>
        /// Gets or sets the gift identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the item identifier.
        /// </summary>
        public int ItemId { get; set; }

        /// <summary>
        /// Gets or sets the donor name.
        /// </summary>
        public string DonorName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the donor, or null.
        /// </summary>
        public string? DonorRole { get; set; }

        /// <summary>
        /// Gets or sets the quantity given.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the gift date.
        /// </summary>
        public DateTime GiftDate { get; set; }

        /// <summary>
        /// Gets or sets when the gift was recorded (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One page of the donor gifts of an in-kind item with the event flags and the item header the page shows.
    /// </summary>
    public class InKindGiftPage: PagedResult<InKindGiftResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (every write is refused).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the In-Kind Gifts module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets today's date in the event's time zone (the latest date a gift may carry).
        /// </summary>
        public DateTime Today { get; set; }

        /// <summary>
        /// Gets or sets the item identifier.
        /// </summary>
        public int ItemId { get; set; }

        /// <summary>
        /// Gets or sets the item name.
        /// </summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the item is active (an inactive item takes no new gift).
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the required quantity of the item, 0 for no fixed target.
        /// </summary>
        public int RequiredQuantity { get; set; }

        /// <summary>
        /// Gets or sets the quantity received over every gift of the item.
        /// </summary>
        public long ReceivedQuantity { get; set; }
    }
}
