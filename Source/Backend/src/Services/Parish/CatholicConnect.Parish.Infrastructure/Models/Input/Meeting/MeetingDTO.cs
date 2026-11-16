namespace CatholicConnect.Parish.Infrastructure.Models.Input.Meeting
{
    /// <summary>
    /// One action item of a meeting: the item, the responsible person (an active member row of the ministry) and the deadline.
    /// </summary>
    public class MeetingActionItemDTO
    {
        /// <summary>Gets or sets the action item (required, at most 100 characters).</summary>
        public string Item { get; set; } = string.Empty;

        /// <summary>Gets or sets the responsible person: the Parish.MinistryMember row of the ministry (required).</summary>
        public int ResponsibleMinistryMemberId { get; set; }

        /// <summary>Gets or sets the deadline (required).</summary>
        public DateTime? Deadline { get; set; }
    }

    /// <summary>
    /// The columns every meeting save sends (add and update): the name, the venue, the attendees, the start and the end, the three texts and the action items.
    /// </summary>
    public class MeetingBaseDTO
    {
        /// <summary>Gets or sets the meeting name (required, at most 100 characters, unique for the ministry).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the venue, or null.</summary>
        public string? Venue { get; set; }

        /// <summary>Gets or sets the number of attendees (required, 0 to 9999).</summary>
        public short? Attendees { get; set; }

        /// <summary>Gets or sets the start (required, not before the ministry's establishment date).</summary>
        public DateTime? StartsAt { get; set; }

        /// <summary>Gets or sets the end (required, not before the start).</summary>
        public DateTime? EndsAt { get; set; }

        /// <summary>Gets or sets the agenda, or null.</summary>
        public string? Agenda { get; set; }

        /// <summary>Gets or sets the proceedings, or null.</summary>
        public string? Proceedings { get; set; }

        /// <summary>Gets or sets the remarks, or null.</summary>
        public string? Remarks { get; set; }

        /// <summary>Gets or sets the action items in their order (replaced as a set on every save).</summary>
        public List<MeetingActionItemDTO> ActionItems { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a meeting: the shared columns and the ministry of the controller's kind. The parish is the token's. Bound from the JSON body of the
    /// SaveMeeting action of the meeting controllers.
    /// </summary>
    public class MeetingDTO: MeetingBaseDTO
    {
        /// <summary>Gets or sets the council, association or community of the controller's kind.</summary>
        public int MinistryId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a meeting: the shared columns and the identifier (the ministry is the row's and never changes). Bound from the JSON body of the
    /// UpdateMeeting action.
    /// </summary>
    public class MeetingUpdateDTO: MeetingBaseDTO
    {
        /// <summary>Gets or sets the identifier of the meeting to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the meetings of one ministry: the ministry and the shared paging, search (prefix of the name) and sort (startsAt, the default latest first, or
    /// name). Bound from the query string of the GetMeetings action.
    /// </summary>
    public class MeetingQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the council, association or community of the controller's kind.</summary>
        public int MinistryId { get; set; }
    }

    /// <summary>
    /// Input DTO of an attachment upload: the meeting and one PDF file (at most 3 MB). Bound from the multipart form of the SaveMeetingAttachment action.
    /// </summary>
    public class MeetingAttachmentDTO
    {
        /// <summary>Gets or sets the meeting.</summary>
        public int MeetingId { get; set; }

        /// <summary>Gets or sets the PDF file.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The attachment row the service records after it stored the file: the meeting, the client's file name (shown only), the server's file name and the size.
    /// </summary>
    public class MeetingAttachmentSaveDTO
    {
        /// <summary>Gets or sets the meeting.</summary>
        public int MeetingId { get; set; }

        /// <summary>Gets or sets the client's file name (without a path).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the file name the server chose under the attachment folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes (at most MeetingLimits.AttachmentMaxBytes, so it fits the int column).</summary>
        public long SizeBytes { get; set; }
    }
}
