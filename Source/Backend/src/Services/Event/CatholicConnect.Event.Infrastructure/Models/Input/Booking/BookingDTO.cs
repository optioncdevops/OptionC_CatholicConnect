namespace CatholicConnect.Event.Infrastructure.Models.Input.Booking
{
    /// <summary>
    /// Input DTO of a new booking: the ticket lines and one attendee per ticket bought. No amount, discount, ticket number or participant is read from the client:
    /// the server prices the order and numbers the tickets (decision P5-7). The event travels in the query string. Bound from the body of
    /// ParticipantBookingController.SaveBooking.
    /// </summary>
    public class BookingDTO
    {
        /// <summary>
        /// Gets or sets the ticket lines (1 to 50).
        /// </summary>
        public List<BookingItemDTO> Items { get; set; } = [];

        /// <summary>
        /// Gets or sets the attendees: one per ticket bought, each naming its ticket (1 to 100).
        /// </summary>
        public List<AttendeeDTO> Attendees { get; set; } = [];
    }

    /// <summary>
    /// One ticket line of a new booking.
    /// </summary>
    public class BookingItemDTO
    {
        /// <summary>
        /// Gets or sets the ticket (Event.Ticket.Id) of the event.
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the number of tickets (1 to 100; the ticket's tickets per order are checked by the server).
        /// </summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// The columns every attendee input has (a new attendee, an edited attendee): the name, the e-mail and the answers to the event's questions. The narrowest
    /// base of AttendeeDTO and AttendeeUpdateDTO.
    /// </summary>
    public class AttendeeBaseDTO
    {
        /// <summary>
        /// Gets or sets the first name of the attendee.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the attendee.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address of the attendee, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the answers to the questions of the event's registration form.
        /// </summary>
        public List<AttendeeAnswerDTO> Answers { get; set; } = [];
    }

    /// <summary>
    /// An attendee of a new booking: the ticket it holds and the base columns.
    /// </summary>
    public class AttendeeDTO: AttendeeBaseDTO
    {
        /// <summary>
        /// Gets or sets the ticket (Event.Ticket.Id) the attendee holds; it must be one of the booking's lines.
        /// </summary>
        public int TicketId { get; set; }
    }

    /// <summary>
    /// An attendee of an existing booking being edited (edit my details): the attendee and the base columns. Tickets and amounts never change (decision P5-12).
    /// </summary>
    public class AttendeeUpdateDTO: AttendeeBaseDTO
    {
        /// <summary>
        /// Gets or sets the attendee (Event.Attendee.Id) of the booking.
        /// </summary>
        public int AttendeeId { get; set; }
    }

    /// <summary>
    /// Input DTO of edit my details: every attendee of the booking with the new names and answers. Bound from the body of ParticipantBookingController.UpdateAttendees.
    /// </summary>
    public class BookingAttendeesDTO
    {
        /// <summary>
        /// Gets or sets the attendees: exactly those of the booking.
        /// </summary>
        public List<AttendeeUpdateDTO> Attendees { get; set; } = [];
    }

    /// <summary>
    /// One answer of an attendee.
    /// </summary>
    public class AttendeeAnswerDTO
    {
        /// <summary>
        /// Gets or sets the question (Event.RegistrationQuestion.Id) of the event.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the answer: a text, one of the values of a radio button or dropdown, or a date (yyyy-MM-dd); a blank answer is no answer.
        /// </summary>
        public string Answer { get; set; } = string.Empty;
    }

    /// <summary>
    /// The paging of a list of the signed-in participant (my bookings, my notifications): page number and size only; newest first.
    /// </summary>
    public class ParticipantPageQueryDTO: PagedQueryDTO
    {
    }
}
