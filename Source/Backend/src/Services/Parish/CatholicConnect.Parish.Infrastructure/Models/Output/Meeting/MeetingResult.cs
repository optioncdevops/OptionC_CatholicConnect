namespace CatholicConnect.Parish.Infrastructure.Models.Output.Meeting
{
    /// <summary>
    /// The columns of a meeting the list and the form share.
    /// </summary>
    public class MeetingBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the meeting name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the venue, or null.</summary>
        public string? Venue { get; set; }

        /// <summary>Gets or sets the number of attendees.</summary>
        public short Attendees { get; set; }

        /// <summary>Gets or sets the start.</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the end.</summary>
        public DateTime EndsAt { get; set; }
    }

    /// <summary>
    /// One row of the meetings list (Parish.usp_Meeting_Manage ActionId 5): the shared columns and the counts.
    /// </summary>
    public class MeetingListResult: MeetingBaseResult
    {
        /// <summary>Gets or sets the number of action items.</summary>
        public int ActionItemCount { get; set; }

        /// <summary>Gets or sets the number of attachments.</summary>
        public int AttachmentCount { get; set; }
    }

    /// <summary>
    /// One action item of a meeting (Parish.usp_Meeting_Manage ActionId 4, second result set).
    /// </summary>
    public class MeetingActionItemResult
    {
        /// <summary>Gets or sets the position of the item.</summary>
        public int RowNo { get; set; }

        /// <summary>Gets or sets the action item.</summary>
        public string Item { get; set; } = string.Empty;

        /// <summary>Gets or sets the responsible member row of the ministry.</summary>
        public int ResponsibleMinistryMemberId { get; set; }

        /// <summary>Gets or sets the responsible person's name, or null.</summary>
        public string? ResponsibleName { get; set; }

        /// <summary>Gets or sets the deadline.</summary>
        public DateTime Deadline { get; set; }
    }

    /// <summary>
    /// One attachment of a meeting (Parish.usp_Meeting_Manage ActionId 4, third result set); the stored file name never leaves the server.
    /// </summary>
    public class MeetingAttachmentResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// One meeting for the form and the print page (Parish.usp_Meeting_Manage ActionId 4): the shared columns, the ministry, the texts, the action items and the
    /// attachments.
    /// </summary>
    public class MeetingResult: MeetingBaseResult
    {
        /// <summary>Gets or sets the ministry.</summary>
        public int MinistryId { get; set; }

        /// <summary>Gets or sets the ministry's name.</summary>
        public string MinistryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the ministry is active (an inactive ministry keeps its meetings read only).</summary>
        public bool MinistryIsActive { get; set; }

        /// <summary>Gets or sets the agenda, or null.</summary>
        public string? Agenda { get; set; }

        /// <summary>Gets or sets the proceedings, or null.</summary>
        public string? Proceedings { get; set; }

        /// <summary>Gets or sets the remarks, or null.</summary>
        public string? Remarks { get; set; }

        /// <summary>Gets or sets the action items in their order.</summary>
        public List<MeetingActionItemResult> ActionItems { get; set; } = [];

        /// <summary>Gets or sets the attachments.</summary>
        public List<MeetingAttachmentResult> Attachments { get; set; } = [];
    }

    /// <summary>
    /// The ministry of a meeting form (Parish.usp_Meeting_Manage ActionId 6, first result set).
    /// </summary>
    public class MeetingMinistryResult
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date (a meeting cannot start before it).</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the ministry is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The lists of the meeting form (Parish.usp_Meeting_Manage ActionId 6): the ministry and the responsible person choices.
    /// </summary>
    public class MeetingOptionsResult
    {
        /// <summary>Gets or sets the ministry, or null when it is not a live one of the parish and kind.</summary>
        public MeetingMinistryResult? Ministry { get; set; }

        /// <summary>Gets or sets the responsible person choices (the active member rows, "Name (Role)").</summary>
        public List<LookupResult> Responsible { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add, update, delete and add attachment actions of Parish.usp_Meeting_Manage.
    /// </summary>
    public class MeetingSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a MeetingSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the remove attachment action (Parish.usp_Meeting_Manage ActionId 8): the result and the file the service deletes.
    /// </summary>
    public class MeetingAttachmentDeleteResult: MeetingSaveResult
    {
        /// <summary>Gets or sets the stored file name of the removed attachment, or null.</summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// The file of one attachment (Parish.usp_Meeting_Manage ActionId 9).
    /// </summary>
    public class MeetingAttachmentFileResult
    {
        /// <summary>Gets or sets the file name under the attachment folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of Parish.usp_Meeting_Manage.
    /// </summary>
    public enum MeetingSaveStatus
    {
        /// <summary>The ministry has a meeting with the name.</summary>
        Exists = -99,

        /// <summary>The ministry is inactive: its meetings are read only.</summary>
        MinistryInactive = -7,

        /// <summary>The start is before the ministry's establishment date.</summary>
        StartsBeforeEstablishment = -4,

        /// <summary>The meeting already has the most attachments allowed.</summary>
        TooManyAttachments = -3,

        /// <summary>A responsible person is not an active member of the ministry.</summary>
        ResponsibleInvalid = -2,

        /// <summary>Not found (the ministry or the meeting is not of the parish and the kind).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
