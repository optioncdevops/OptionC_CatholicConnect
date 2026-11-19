namespace CatholicConnect.Event.Infrastructure.Models.Output.Ticket
{
    /// <summary>
    /// One ticket as the discount form lists it (Event.usp_Discount_Manage ActionId 6): the identifier, the name (its ticket type), free or paid, the price and the
    /// available quantity (0 = unlimited). The narrowest base of TicketResult.
    /// </summary>
    public class TicketOptionResult: EventLookupResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the ticket is paid.
        /// </summary>
        public bool IsPaid { get; set; }

        /// <summary>
        /// Gets or sets the price (0 for a free ticket).
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the available quantity (0 = unlimited).
        /// </summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// One ticket of an event as the list and the edit form show it (Event.usp_Ticket_Manage ActionIds 4 and 5): the option columns plus the ticket type, the
    /// description, the sales period (dates and times of the event's time zone), the tickets per order and the server-generated code.
    /// </summary>
    public class TicketResult: TicketOptionResult
    {
        /// <summary>
        /// Gets or sets the ticket type (support data node 8).
        /// </summary>
        public int TicketTypeId { get; set; }

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the first day of the sales period (yyyy-MM-dd, the event's time zone).
        /// </summary>
        public string SalesStartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start time of the sales period (HH:mm, the event's time zone).
        /// </summary>
        public string SalesStartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last day of the sales period (yyyy-MM-dd, the event's time zone).
        /// </summary>
        public string SalesEndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end time of the sales period (HH:mm, the event's time zone).
        /// </summary>
        public string SalesEndTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the fewest tickets of one order.
        /// </summary>
        public int MinPerOrder { get; set; }

        /// <summary>
        /// Gets or sets the most tickets of one order.
        /// </summary>
        public int MaxPerOrder { get; set; }

        /// <summary>
        /// Gets or sets the server-generated ticket code ("TK" and 10 characters), unique and never changed.
        /// </summary>
        public string Barcode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the tickets sold: the attendees (one per seat) of the bookings that are not Cancelled. Filled by the list (ActionId 5) only; 0 on the edit form.
        /// </summary>
        public int SoldCount { get; set; }
    }

    /// <summary>
    /// One page of the tickets of an event with the event header of the content lists and what the ticket form needs: the number of participants (the limited
    /// quantities may not exceed it), the end of the event (the sales period may not end later) and the time zone the dates and times are in.
    /// </summary>
    public class TicketPage: EventContentPage<TicketResult>
    {
        /// <summary>
        /// Gets or sets the number of participants of the event.
        /// </summary>
        public int NumberOfParticipants { get; set; }

        /// <summary>
        /// Gets or sets the end date of the event (yyyy-MM-dd, the event's time zone).
        /// </summary>
        public string EventEndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end time of the event (HH:mm, the event's time zone).
        /// </summary>
        public string EventEndTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time zone of the event (a name of sys.time_zone_info).
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;
    }
}
