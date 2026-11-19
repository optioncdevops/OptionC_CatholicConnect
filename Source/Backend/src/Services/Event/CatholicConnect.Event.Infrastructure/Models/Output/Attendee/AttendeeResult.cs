namespace CatholicConnect.Event.Infrastructure.Models.Output.Attendee
{
    /// <summary>
    /// One attendee row of the attendee list, the check-in list and the check-in answers (decision P6-2, P6-6). Times are UTC.
    /// </summary>
    public class AttendeeRowResult
    {
        /// <summary>
        /// Gets or sets the attendee identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the attendee code (AT and ten characters), the check-in code.
        /// </summary>
        public string AttendeeCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ticket the attendee holds.
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket (its ticket type).
        /// </summary>
        public string TicketName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of the ticket (its place in the sale of the ticket).
        /// </summary>
        public int TicketNumber { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the ticket is paid.
        /// </summary>
        public bool IsPaid { get; set; }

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
        /// Gets or sets how the attendee was added (AttendeeSource: 1 participant booking, 2 staff add, 3 import).
        /// </summary>
        public int Source { get; set; }

        /// <summary>
        /// Gets or sets when the attendee was checked in (UTC), or null when not.
        /// </summary>
        public DateTime? CheckedInAt { get; set; }

        /// <summary>
        /// Gets or sets when the attendee was added (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One page of the attendees of an event with the event header (name, Completed).
    /// </summary>
    public class AttendeePage: PagedResult<AttendeeRowResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (the page is read-only).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets the registration questions of the event in the order of the form: the lists show one column per question.
        /// </summary>
        public List<RegistrationQuestionResult> Questions { get; set; } = [];

        /// <summary>
        /// Gets or sets the answers of the attendees of this page (one row per attendee and question; an unanswered question has no row).
        /// </summary>
        public List<AttendeeAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// The attendee of the detail answer: the row columns and the answers to the event's questions.
    /// </summary>
    public class AttendeeDetailRowResult: AttendeeRowResult
    {
        /// <summary>
        /// Gets or sets the answers of the attendee.
        /// </summary>
        public List<AttendeeAnswerResult> Answers { get; set; } = [];
    }

    /// <summary>
    /// A live ticket of the event as the attendee form offers it.
    /// </summary>
    public class AttendeeTicketResult
    {
        /// <summary>
        /// Gets or sets the ticket identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket (its ticket type).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the ticket is paid.
        /// </summary>
        public bool IsPaid { get; set; }

        /// <summary>
        /// Gets or sets the price of the ticket.
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the available quantity (0 = unlimited).
        /// </summary>
        public int Quantity { get; set; }
    }

    /// <summary>
    /// The attendee detail: the event header, the attendee (null for the blank add form), the questions of the event and its live tickets.
    /// </summary>
    public class AttendeeDetailResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets the attendee, or null when the answer is the blank add form.
        /// </summary>
        public AttendeeDetailRowResult? Attendee { get; set; }

        /// <summary>
        /// Gets or sets the questions of the event's registration form, in their order.
        /// </summary>
        public List<RegistrationQuestionResult> Questions { get; set; } = [];

        /// <summary>
        /// Gets or sets the live tickets of the event.
        /// </summary>
        public List<AttendeeTicketResult> Tickets { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of a check-in or an undo (Event.usp_Attendee_Manage ActionIds 7 and 8): the result code and the attendee columns (empty when the attendee was not found).
    /// </summary>
    public class CheckInOutcomeResult: AttendeeRowResult
    {
        /// <summary>
        /// Gets or sets the result: 1, or an AttendeeSaveStatus (not part of the JSON answer; the status code carries it).
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of an import (Event.usp_Attendee_Manage ActionId 6): the number of attendees imported (or a code) and the warning count.
    /// </summary>
    public class AttendeeImportOutcomeResult
    {
        /// <summary>
        /// Gets or sets the result: the number of attendees imported (positive), or an AttendeeSaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets how many imported rows use an e-mail address that is already used in the event or earlier in the file.
        /// </summary>
        public int DuplicateEmails { get; set; }

        /// <summary>
        /// Gets or sets the rows the procedure refused (only with the code -22); read from the second result set.
        /// </summary>
        public List<AttendeeImportRowResult> Errors { get; set; } = [];
    }

    /// <summary>
    /// One error row of an import: the worksheet row and what is wrong. Also the item of the 422 answer of ImportAttendees.
    /// </summary>
    public class AttendeeImportRowResult
    {
        /// <summary>
        /// Gets or sets the worksheet row number (the header is row 1).
        /// </summary>
        public int Row { get; set; }

        /// <summary>
        /// Gets or sets what is wrong with the row.
        /// </summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// The success answer of an import.
    /// </summary>
    public class AttendeeImportResult
    {
        /// <summary>
        /// Gets or sets the number of attendees imported.
        /// </summary>
        public int ImportedCount { get; set; }

        /// <summary>
        /// Gets or sets the number of rows whose e-mail address is used more than once (a warning).
        /// </summary>
        public int DuplicateEmailCount { get; set; }
    }

    /// <summary>
    /// A live ticket of the event as the import template and the import validation know it.
    /// </summary>
    public class ImportTicketResult
    {
        /// <summary>
        /// Gets or sets the ticket identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the ticket (its ticket type), the value of the Ticket column.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the ticket is paid.
        /// </summary>
        public bool IsPaid { get; set; }
    }

    /// <summary>
    /// What the import template and the import validation need of an event: the header, the live tickets and the questions of the registration form.
    /// </summary>
    public class AttendeeImportTemplateResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets the live tickets of the event.
        /// </summary>
        public List<ImportTicketResult> Tickets { get; set; } = [];

        /// <summary>
        /// Gets or sets the questions of the event's registration form, in their order.
        /// </summary>
        public List<RegistrationQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// How an attendee was added (Event.Booking.Source; the values are stored and never renumbered).
    /// </summary>
    public enum AttendeeSource
    {
        /// <summary>Booked by a participant in the public portal.</summary>
        Participant = 1,

        /// <summary>Added by staff.</summary>
        Staff = 2,

        /// <summary>Imported from an Excel file.</summary>
        Import = 3
    }

    /// <summary>
    /// The result codes of Event.usp_Attendee_Manage (script 096); the numbers are those of BookingSaveStatus and TicketingSaveStatus where the meaning is the same.
    /// </summary>
    public enum AttendeeSaveStatus
    {
        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The attendee belongs to a participant booking and cannot be deleted.</summary>
        ParticipantBooking = -14,

        /// <summary>The attendee is already checked in (also: a checked-in attendee cannot be deleted).</summary>
        AlreadyCheckedIn = -15,

        /// <summary>The ticket is not a live ticket of the event.</summary>
        TicketInvalid = -16,

        /// <summary>Sold out: the ticket quantity, the event's participants or the max registrations.</summary>
        SoldOut = -17,

        /// <summary>A required answer is missing.</summary>
        AnswerMissing = -18,

        /// <summary>An answer is not valid for its question.</summary>
        AnswerInvalid = -19,

        /// <summary>The attendee is not checked in (undo).</summary>
        NotCheckedIn = -21,

        /// <summary>An import row is wrong (the second result set lists the rows).</summary>
        RowError = -22,

        /// <summary>The event, or the attendee, is not found in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
