namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Meeting
{
    /// <summary>
    /// One action item of a meeting: what is to be done, who is responsible (an active member of the ministry) and the deadline. The order of the list is the order shown.
    /// </summary>
    public class MeetingActionItemDTO
    {
        /// <summary>
        /// Gets or sets the action item text.
        /// </summary>
        public string Item { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the responsible person (user id), an active member of the ministry.
        /// </summary>
        public int ResponsibleUserId { get; set; }

        /// <summary>
        /// Gets or sets the deadline (not before the meeting day).
        /// </summary>
        public DateTime Deadline { get; set; }
    }

    /// <summary>
    /// The editable columns every meeting save sends (add and update). The diocese, the ministry kind and the audit columns are never part of the body: the ministry kind is the
    /// controller's, the diocese is the signed-in user's. The attachments are added and removed by their own calls.
    /// </summary>
    public class MeetingBaseDTO
    {
        /// <summary>
        /// Gets or sets the meeting name, unique among the meetings of the ministry.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the venue, or null.
        /// </summary>
        public string? Venue { get; set; }

        /// <summary>
        /// Gets or sets the number of attendees.
        /// </summary>
        public int Attendees { get; set; }

        /// <summary>
        /// Gets or sets the start of the meeting (date and time).
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the end of the meeting (date and time), after the start.
        /// </summary>
        public DateTime EndsAt { get; set; }

        /// <summary>
        /// Gets or sets the agenda (plain text), or null.
        /// </summary>
        public string? Agenda { get; set; }

        /// <summary>
        /// Gets or sets the proceedings (plain text), or null.
        /// </summary>
        public string? Proceedings { get; set; }

        /// <summary>
        /// Gets or sets the remarks (plain text), or null.
        /// </summary>
        public string? Remarks { get; set; }

        /// <summary>
        /// Gets or sets the action items. Null leaves the saved items as they are (an update); a list, even an empty one, is the new full list.
        /// </summary>
        public List<MeetingActionItemDTO>? ActionItems { get; set; }
    }

    /// <summary>
    /// Input DTO to add a meeting: the editable columns plus the ministry the controller's kind names.
    /// </summary>
    public class MeetingDTO: MeetingBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the ministry the meeting belongs to.
        /// </summary>
        public int OwnerId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a meeting: the editable columns plus the identifier. The ministry is the row's own: an update never moves a meeting.
    /// </summary>
    public class MeetingUpdateDTO: MeetingBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the meeting to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the meeting list of one ministry: paging, search (prefix of the name) and sort (startsAt, name).
    /// </summary>
    public class MeetingQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the ministry whose meetings are listed.
        /// </summary>
        public int OwnerId { get; set; }
    }

    /// <summary>
    /// Query of the form lists of a ministry: the ministry, a prefix of the first or last name of the responsible-person choices and the number of rows wanted.
    /// </summary>
    public class MeetingPersonQueryDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the ministry.
        /// </summary>
        public int OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the prefix of the first or last name, or null for the first rows by name.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Gets or sets the number of rows wanted (1 to the maximum, default 10).
        /// </summary>
        public int PageSize { get; set; } = 10;
    }

    /// <summary>
    /// Names one attachment of one meeting: used by the download and the removal. The attachment is always looked up by both identifiers and the diocese.
    /// </summary>
    public class MeetingAttachmentKeyDTO
    {
        /// <summary>
        /// Gets or sets the meeting identifier.
        /// </summary>
        public int MeetingId { get; set; }

        /// <summary>
        /// Gets or sets the attachment identifier.
        /// </summary>
        public int AttachmentId { get; set; }
    }

    /// <summary>
    /// Input DTO of the attachment upload: the meeting and the one PDF file (bound from the multipart form).
    /// </summary>
    public class MeetingAttachmentDTO
    {
        /// <summary>
        /// Gets or sets the meeting the file is added to.
        /// </summary>
        public int MeetingId { get; set; }

        /// <summary>
        /// Gets or sets the uploaded PDF file.
        /// </summary>
        public IFormFile? File { get; set; }
    }
}
