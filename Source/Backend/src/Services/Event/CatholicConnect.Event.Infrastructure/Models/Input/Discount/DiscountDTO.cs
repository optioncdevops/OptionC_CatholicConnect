namespace CatholicConnect.Event.Infrastructure.Models.Input.Discount
{
    /// <summary>
    /// Input DTO to add or update a discount of a ticket of an event: the ticket, the code, the offer type with its fields (offer 1 the tickets to buy and to get;
    /// offers 2 and 3 the value and the tickets it applies to), an optional validity and an optional usage limit. The fields of the other offer types are ignored
    /// (stored empty). The event is the eventId of the query string; the parish and the user who saves are never part of the request. Bound from the JSON body of
    /// DiscountController.SaveDiscount and UpdateDiscount.
    /// </summary>
    public class DiscountDTO
    {
        /// <summary>
        /// Gets or sets the ticket the discount is for (a live ticket of the event).
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the discount code (1 to 30 letters, digits, hyphens or underscores; unique among the discounts of the event, any letter case).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the offer type: 1 Buy X Get Y Free, 2 Reduction (a fixed amount per ticket), 3 Percentage.
        /// </summary>
        public int OfferType { get; set; }

        /// <summary>
        /// Gets or sets the tickets to buy of an offer 1 discount (1 to 99), or null.
        /// </summary>
        public int? BuyQuantity { get; set; }

        /// <summary>
        /// Gets or sets the free tickets of an offer 1 discount (1 to 99), or null.
        /// </summary>
        public int? GetQuantity { get; set; }

        /// <summary>
        /// Gets or sets the reduction (offer 2: above 0, below the ticket price) or the percentage (offer 3: above 0, at most 100), or null.
        /// </summary>
        public decimal? Value { get; set; }

        /// <summary>
        /// Gets or sets the tickets an offer 2 or 3 discount applies to: 1 all, 2 specific ticket numbers, 3 a range of ticket numbers; or null.
        /// </summary>
        public int? AppliesTo { get; set; }

        /// <summary>
        /// Gets or sets the ticket numbers: "1,2,5" (applies to 2) or "1-10" (applies to 3); at most 30 characters; or null.
        /// </summary>
        public string? TicketNumbers { get; set; }

        /// <summary>
        /// Gets or sets the first day the discount is valid (yyyy-MM-dd, the event's time zone), or null for no start.
        /// </summary>
        public string? ValidFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the discount is valid (yyyy-MM-dd, the event's time zone), or null for no end.
        /// </summary>
        public string? ValidTo { get; set; }

        /// <summary>
        /// Gets or sets the most tickets the discount applies to (1 to 99,999), or null for no limit.
        /// </summary>
        public int? UsageLimit { get; set; }
    }

    /// <summary>
    /// Query of the price preview of one order of a ticket: the event, the ticket and the number of tickets. Bound from the query string of
    /// DiscountController.GetPricePreview.
    /// </summary>
    public class PricePreviewQueryDTO
    {
        /// <summary>
        /// Gets or sets the event (an event of the signed-in user's parish).
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the ticket (a live ticket of the event).
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the number of tickets of the order (1 to 100; the procedure also checks the tickets per order of the ticket).
        /// </summary>
        public int Quantity { get; set; }
    }
}
