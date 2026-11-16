namespace CatholicConnect.Event.Infrastructure.Models.Input.Attendee
{
    /// <summary>
    /// Query of the attendee list of one event (AttendeeController.GetAttendees and CheckInController.GetCheckIns): the shared paging, search and sort values with the
    /// event, plus the ticket, paid and check-in filters. The sort names (name, ticket, email, checkedInAt) are those of Event.usp_Attendee_Manage ActionId 1; an unknown
    /// name falls back to the default order.
    /// </summary>
    public class AttendeeQueryDTO: EventContentQueryDTO
    {
        /// <summary>
        /// Gets or sets the ticket of the event the list is limited to, or null for every ticket.
        /// </summary>
        public int? TicketId { get; set; }

        /// <summary>
        /// Gets or sets whether the list is limited to paid tickets (true) or free tickets (false), or null for both.
        /// </summary>
        public bool? IsPaid { get; set; }

        /// <summary>
        /// Gets or sets whether the list is limited to attendees who are checked in (true) or not (false), or null for both.
        /// </summary>
        public bool? CheckedIn { get; set; }
    }

    /// <summary>
    /// Input DTO of the check-in by code (CheckInController.CheckIn): the attendee code typed or scanned into the scan box. The event travels in the query string.
    /// </summary>
    public class CheckInDTO
    {
        /// <summary>
        /// Gets or sets the attendee code (AT and ten characters, any letter case).
        /// </summary>
        public string AttendeeCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the attendee import (AttendeeController.ImportAttendees): the Excel file, the multipart part "file". The event travels in the query string.
    /// </summary>
    public class AttendeeImportDTO
    {
        /// <summary>
        /// Gets or sets the uploaded workbook (.xlsx, at most 2 MB), or null when none was sent.
        /// </summary>
        public IFormFile? File { get; set; }
    }
}
