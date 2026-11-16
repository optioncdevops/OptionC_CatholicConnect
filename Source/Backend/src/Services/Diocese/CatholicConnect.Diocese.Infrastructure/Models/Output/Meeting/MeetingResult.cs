namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Meeting
{
    /// <summary>
    /// The columns every read of a meeting returns (Diocese.usp_Meeting_Manage ActionIds 4 and 5).
    /// </summary>
    public class MeetingBaseResult
    {
        /// <summary>
        /// Gets or sets the meeting identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the meeting name.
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
        /// Gets or sets the start of the meeting.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the end of the meeting.
        /// </summary>
        public DateTime EndsAt { get; set; }
    }

    /// <summary>
    /// A meeting as the list shows it (Diocese.usp_Meeting_Manage ActionId 5): the base columns and the number of action items and attachments.
    /// </summary>
    public class MeetingSummaryResult: MeetingBaseResult
    {
        /// <summary>
        /// Gets or sets the number of action items.
        /// </summary>
        public int ActionItemCount { get; set; }

        /// <summary>
        /// Gets or sets the number of attachments.
        /// </summary>
        public int AttachmentCount { get; set; }
    }

    /// <summary>
    /// A meeting with every field of the form (Diocese.usp_Meeting_Manage ActionId 4) and its action items and attachments. It is a type of its own: Dapper caches the parameter
    /// reader of a procedure per primary result type, so the list and the single-row read of one procedure must not share a type.
    /// </summary>
    public class MeetingResult: MeetingBaseResult
    {
        /// <summary>
        /// Gets or sets the agenda, or null.
        /// </summary>
        public string? Agenda { get; set; }

        /// <summary>
        /// Gets or sets the proceedings, or null.
        /// </summary>
        public string? Proceedings { get; set; }

        /// <summary>
        /// Gets or sets the remarks, or null.
        /// </summary>
        public string? Remarks { get; set; }

        /// <summary>
        /// Gets or sets the name of the ministry the meeting belongs to.
        /// </summary>
        public string MinistryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date of the ministry (a meeting cannot start before it).
        /// </summary>
        public DateTime MinistryEstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the ministry is active (the minutes of an inactive ministry are read only).
        /// </summary>
        public bool MinistryIsActive { get; set; }

        /// <summary>
        /// Gets or sets the action items in order.
        /// </summary>
        public List<MeetingActionItemResult> ActionItems { get; set; } = [];

        /// <summary>
        /// Gets or sets the attachments.
        /// </summary>
        public List<MeetingAttachmentResult> Attachments { get; set; } = [];
    }

    /// <summary>
    /// One action item of a meeting.
    /// </summary>
    public class MeetingActionItemResult
    {
        /// <summary>
        /// Gets or sets the position of the item (1 is first).
        /// </summary>
        public int RowNo { get; set; }

        /// <summary>
        /// Gets or sets the action item text.
        /// </summary>
        public string Item { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the responsible person (user id).
        /// </summary>
        public int ResponsibleUserId { get; set; }

        /// <summary>
        /// Gets or sets the full name of the responsible person.
        /// </summary>
        public string ResponsibleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the deadline.
        /// </summary>
        public DateTime Deadline { get; set; }
    }

    /// <summary>
    /// One attachment of a meeting as the form lists it: the client's file name (shown only) and the size. The stored name never leaves the server.
    /// </summary>
    public class MeetingAttachmentResult
    {
        /// <summary>
        /// Gets or sets the attachment identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the file name the client uploaded (shown, never used as a path).
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size in bytes.
        /// </summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The ministry of a meeting as the form needs it (Diocese.usp_Meeting_Manage ActionId 6, first result set).
    /// </summary>
    public class MeetingOwnerResult
    {
        /// <summary>
        /// Gets or sets the name of the ministry.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the ministry is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// A person that may be responsible for an action item (Diocese.usp_Meeting_Manage ActionId 6, second result set).
    /// </summary>
    public class MeetingPersonResult
    {
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The form lists of a meeting: the ministry and the active members that may be responsible.
    /// </summary>
    public class MeetingOptionsResult
    {
        /// <summary>
        /// Gets or sets the ministry, or null when it is not a live one of the diocese and kind.
        /// </summary>
        public MeetingOwnerResult? Ministry { get; set; }

        /// <summary>
        /// Gets or sets the people that may be responsible.
        /// </summary>
        public List<MeetingPersonResult> People { get; set; } = [];
    }

    /// <summary>
    /// The file of one attachment (Diocese.usp_Meeting_Manage ActionId 9): the server's stored name and the client's original name.
    /// </summary>
    public class MeetingAttachmentFileResult
    {
        /// <summary>
        /// Gets or sets the name of the stored file under the meeting folder.
        /// </summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the file name the client uploaded.
        /// </summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The stored name of one attachment file of a meeting (Diocese.usp_Meeting_Manage ActionId 10), read before a delete so the service can remove the files.
    /// </summary>
    public class MeetingFileNameResult
    {
        /// <summary>
        /// Gets or sets the name of the stored file under the meeting folder.
        /// </summary>
        public string StoredFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome of removing an attachment (Diocese.usp_Meeting_Manage ActionId 8): the code and the stored name the service deletes.
    /// </summary>
    public class MeetingAttachmentRemoveResult
    {
        /// <summary>
        /// Gets or sets the result code: 1 removed, 0 not found, -7 the ministry is inactive.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the stored file name to delete, or null.
        /// </summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// The result codes of the add, update, delete and attachment-add actions of Diocese.usp_Meeting_Manage (an add returns the new id when positive).
    /// </summary>
    public enum MeetingSaveStatus
    {
        /// <summary>The meeting already has the most attachments allowed.</summary>
        AttachmentLimit = -12,

        /// <summary>The ministry is inactive: its minutes are read only.</summary>
        MinistryInactive = -7,

        /// <summary>A deadline is before the meeting day, or missing.</summary>
        DeadlineBeforeMeeting = -5,

        /// <summary>The start is before the ministry's establishment date.</summary>
        StartedBeforeEstablished = -4,

        /// <summary>The end is not after the start.</summary>
        EndNotAfterStart = -3,

        /// <summary>A responsible person is not an active member of the ministry.</summary>
        ResponsibleInvalid = -2,

        /// <summary>The ministry already has a meeting with the name.</summary>
        NameExists = -99,

        /// <summary>The ministry or the meeting does not exist in the diocese (or is of another kind).</summary>
        NotFound = 0,

        /// <summary>The meeting was updated, deleted or the attachment removed.</summary>
        Done = 1
    }
}
