namespace CatholicConnect.Event.Infrastructure.Models.Output.Discount
{
    /// <summary>
    /// One discount of an event as the list and the edit form show it (Event.usp_Discount_Manage ActionIds 4 and 5): the code, the ticket and its name, the offer
    /// type with its fields (the fields of the other types are null), the validity (yyyy-MM-dd, the event's time zone) and the usage limit.
    /// </summary>
    public class DiscountResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the discount code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ticket the discount is for.
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket (its ticket type).
        /// </summary>
        public string TicketName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the offer type: 1 Buy X Get Y Free, 2 Reduction, 3 Percentage.
        /// </summary>
        public int OfferType { get; set; }

        /// <summary>
        /// Gets or sets the tickets to buy of an offer 1 discount, or null.
        /// </summary>
        public int? BuyQuantity { get; set; }

        /// <summary>
        /// Gets or sets the free tickets of an offer 1 discount, or null.
        /// </summary>
        public int? GetQuantity { get; set; }

        /// <summary>
        /// Gets or sets the reduction (offer 2) or the percentage (offer 3), or null.
        /// </summary>
        public decimal? Value { get; set; }

        /// <summary>
        /// Gets or sets the tickets an offer 2 or 3 discount applies to: 1 all, 2 specific numbers, 3 a range; or null.
        /// </summary>
        public int? AppliesTo { get; set; }

        /// <summary>
        /// Gets or sets the ticket numbers ("1,2,5") or the range ("1-10"), or null.
        /// </summary>
        public string? TicketNumbers { get; set; }

        /// <summary>
        /// Gets or sets the first day the discount is valid, or null.
        /// </summary>
        public string? ValidFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the discount is valid, or null.
        /// </summary>
        public string? ValidTo { get; set; }

        /// <summary>
        /// Gets or sets the most tickets the discount applies to, or null.
        /// </summary>
        public int? UsageLimit { get; set; }
    }

    /// <summary>
    /// The price preview of one order of a ticket (Event.usp_Discount_Manage ActionId 7): the ticket, the unit price and the quantity, the amount before discounts,
    /// the discount and the total, and the codes of the discounts that applied. Result is the outcome code of the procedure (1, 0 not found, -14 the quantity is
    /// outside the tickets per order), read by the service.
    /// </summary>
    public class PricePreviewResult
    {
        /// <summary>
        /// Gets or sets the outcome of the procedure: 1, or a TicketingSaveStatus (NotFound, QuantityOutsideOrder).
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket (its ticket type).
        /// </summary>
        public string? TicketName { get; set; }

        /// <summary>
        /// Gets or sets the price of one ticket.
        /// </summary>
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Gets or sets the number of tickets.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the amount before discounts (unit price times quantity).
        /// </summary>
        public decimal TicketAmount { get; set; }

        /// <summary>
        /// Gets or sets the total discount.
        /// </summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>
        /// Gets or sets the amount to pay (the amount before discounts less the discount).
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Gets or sets the codes of the discounts that applied, comma separated, or null when none did.
        /// </summary>
        public string? DiscountCodes { get; set; }
    }
}
