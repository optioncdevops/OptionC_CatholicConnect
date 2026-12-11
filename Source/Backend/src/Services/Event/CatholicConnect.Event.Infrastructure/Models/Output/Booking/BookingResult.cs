namespace CatholicConnect.Event.Infrastructure.Models.Output.Booking
{
    /// <summary>
    /// The columns every booking output of the participant shows (a row of my bookings, the booking page): the narrowest base of MyBookingResult and
    /// BookingDetailResult. Dates and times of the event are in its time zone (yyyy-MM-dd, HH:mm).
    /// </summary>
    public class BookingHeaderResult
    {
        /// <summary>
        /// Gets or sets the booking identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the booking code (BK and ten characters).
        /// </summary>
        public string BookingCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mode of the event (0 in person, 1 online, 2 both).
        /// </summary>
        public int ModeOfEvent { get; set; }

        /// <summary>
        /// Gets or sets the start date of the event in its time zone.
        /// </summary>
        public string EventStartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start time of the event in its time zone.
        /// </summary>
        public string EventStartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time zone of the event.
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status of the booking (BookingStatus: 1 Pending Payment, 2 Confirmed, 3 Cancelled).
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets the total to pay.
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Gets or sets when the booking was made (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (the attendees can no longer be edited).
        /// </summary>
        public bool IsCompleted { get; set; }
    }

    /// <summary>
    /// A row of my bookings (my events).
    /// </summary>
    public class MyBookingResult: BookingHeaderResult
    {
        /// <summary>
        /// Gets or sets the number of tickets of the booking.
        /// </summary>
        public int TicketCount { get; set; }
    }

    /// <summary>
    /// One booking of the participant with its lines, attendees and answers, and the questions of the event (the edit my details form).
    /// </summary>
    public class BookingDetailResult: BookingHeaderResult
    {
        /// <summary>
        /// Gets or sets the price of the tickets before discounts.
        /// </summary>
        public decimal TicketAmount { get; set; }

        /// <summary>
        /// Gets or sets the discounts of the booking.
        /// </summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the participant (the booking mail goes to it).
        /// </summary>
        public string ParticipantEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name of the participant (the greeting of the booking mail).
        /// </summary>
        public string ParticipantFirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ticket lines.
        /// </summary>
        public List<BookingItemResult> Items { get; set; } = [];

        /// <summary>
        /// Gets or sets the attendees with their answers.
        /// </summary>
        public List<AttendeeResult> Attendees { get; set; } = [];

        /// <summary>
        /// Gets or sets the questions of the event's registration form, in their order.
        /// </summary>
        public List<RegistrationQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// One ticket line of a booking, priced by the server.
    /// </summary>
    public class BookingItemResult
    {
        /// <summary>
        /// Gets or sets the line identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the ticket.
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket (its ticket type).
        /// </summary>
        public string TicketName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of tickets.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the price of one ticket.
        /// </summary>
        public decimal UnitPrice { get; set; }

        /// <summary>
        /// Gets or sets the price of the line before discounts.
        /// </summary>
        public decimal TicketAmount { get; set; }

        /// <summary>
        /// Gets or sets the discounts of the line.
        /// </summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>
        /// Gets or sets the total of the line.
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Gets or sets the discount codes that applied, or null.
        /// </summary>
        public string? DiscountCodes { get; set; }
    }

    /// <summary>
    /// One attendee of a booking.
    /// </summary>
    public class AttendeeResult
    {
        /// <summary>
        /// Gets or sets the attendee identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the ticket the attendee holds.
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket.
        /// </summary>
        public string TicketName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of the ticket (its place in the sale of the ticket).
        /// </summary>
        public int TicketNumber { get; set; }

        /// <summary>
        /// Gets or sets the attendee's code (AT and ten characters), the check-in code of phase 6.
        /// </summary>
        public string AttendeeCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the answers of the attendee.
        /// </summary>
        public List<AttendeeAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// One answer of an attendee.
    /// </summary>
    public class AttendeeAnswerResult
    {
        /// <summary>
        /// Gets or sets the attendee.
        /// </summary>
        public int AttendeeId { get; set; }

        /// <summary>
        /// Gets or sets the question.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the answer.
        /// </summary>
        public string Answer { get; set; } = string.Empty;
    }

    /// <summary>
    /// One booking of the staff orders list (the legacy View Booking grid plus the booking code and status, decision P5-16).
    /// </summary>
    public class OrderResult
    {
        /// <summary>
        /// Gets or sets the booking identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the booking code.
        /// </summary>
        public string BookingCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the buyer (the participant).
        /// </summary>
        public string BuyerName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address of the buyer.
        /// </summary>
        public string BuyerEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the names of the tickets of the booking.
        /// </summary>
        public string Tickets { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of tickets.
        /// </summary>
        public int TicketCount { get; set; }

        /// <summary>
        /// Gets or sets when the booking was made (UTC).
        /// </summary>
        public DateTime BookedAt { get; set; }

        /// <summary>
        /// Gets or sets the total of the booking.
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Gets or sets the discount codes that applied, or null.
        /// </summary>
        public string? DiscountCodes { get; set; }

        /// <summary>
        /// Gets or sets the status (BookingStatus).
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One page of the orders of an event with the event header (name, Completed).
    /// </summary>
    public class OrderPage: PagedResult<OrderResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed.
        /// </summary>
        public bool IsCompleted { get; set; }
    }

    /// <summary>
    /// The status of a booking (Event.Booking.Status; the values are stored and never renumbered).
    /// </summary>
    public enum BookingStatus
    {
        /// <summary>Saved; waits for the payment of a paid order.</summary>
        PendingPayment = 1,

        /// <summary>Confirmed: a free order, or a paid order whose payment the provider confirmed.</summary>
        Confirmed = 2,

        /// <summary>Cancelled (reserved; no action of phase 5 cancels).</summary>
        Cancelled = 3
    }

    /// <summary>
    /// The result codes of Event.usp_Booking_Manage (script 093); the numbers are those of TicketingSaveStatus where the meaning is the same.
    /// </summary>
    public enum BookingSaveStatus
    {
        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>A quantity is outside the tickets per order of its ticket.</summary>
        QuantityOutsideOrder = -14,

        /// <summary>Registration is off, or today is outside its dates.</summary>
        RegistrationClosed = -15,

        /// <summary>A ticket is not a live ticket of the event, or now is outside its sales period.</summary>
        TicketNotOnSale = -16,

        /// <summary>Sold out: the ticket quantity, the event's participants or the max registrations.</summary>
        SoldOut = -17,

        /// <summary>A required answer is missing.</summary>
        AnswerMissing = -18,

        /// <summary>An answer is not valid for its question.</summary>
        AnswerInvalid = -19,

        /// <summary>The attendees do not match the tickets (or the booking's attendees).</summary>
        AttendeesMismatch = -20,

        /// <summary>The booking is already cancelled.</summary>
        AlreadyCancelled = -21,

        /// <summary>The event, or the booking, is not found.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
