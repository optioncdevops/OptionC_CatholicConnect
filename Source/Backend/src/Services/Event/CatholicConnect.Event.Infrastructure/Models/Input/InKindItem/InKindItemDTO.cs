namespace CatholicConnect.Event.Infrastructure.Models.Input.InKindItem
{
    /// <summary>
    /// Input DTO of an in-kind gift item (add and edit, decision P8-6): the item name and the required quantity (0 = no fixed target).
    /// </summary>
    public class InKindItemDTO
    {
        /// <summary>
        /// Gets or sets the item name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the required quantity, 0 for no fixed target.
        /// </summary>
        public int RequiredQuantity { get; set; }
    }

    /// <summary>
    /// Input DTO of a donor gift of an in-kind item (add and edit, decision P8-8): the donor name, the donor role, the quantity and the gift date.
    /// </summary>
    public class InKindGiftDTO
    {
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
        /// Gets or sets the gift date (yyyy-MM-dd); it cannot be in the future in the event's time zone.
        /// </summary>
        public string GiftDate { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of the gifts of one in-kind item: the shared paging, search and sort values plus the event and the item. Bound from the query string of
    /// InKindItemController.GetInKindGifts; the sort names (date, name, quantity) are in the header of Event.usp_InKindItem_Manage (script 117).
    /// </summary>
    public class InKindGiftQueryDTO: EventContentQueryDTO
    {
        /// <summary>
        /// Gets or sets the item whose gifts are listed (an item of the event).
        /// </summary>
        public int ItemId { get; set; }
    }
}
