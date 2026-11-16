namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Announcement
{
    /// <summary>
    /// An announcement as the list shows it (Diocese.usp_Announcement_Manage ActionId 5): no text, the audience names joined.
    /// </summary>
    public class AnnouncementSummaryResult
    {
        /// <summary>
        /// Gets or sets the announcement identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day the announcement is shown.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the announcement is shown, or null for no end.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets whether the signed-in user wrote the announcement: only the author can edit or delete it.
        /// </summary>
        public bool IsAuthor { get; set; }

        /// <summary>
        /// Gets or sets who the announcement is posted to: the audience names joined with ", ".
        /// </summary>
        public string? PostTo { get; set; }
    }

    /// <summary>
    /// One audience: a role (a positive id) or a special audience (-1 All, -3 Parish, -5 Diocese Ministries Head, -6 Parish Ministries Head) with its name.
    /// </summary>
    public class AnnouncementAudienceResult
    {
        /// <summary>
        /// Gets or sets the audience code.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the audience name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One audience the diocese can address (Diocese.usp_Announcement_Manage ActionId 6). It is a type of its own because Dapper caches the reader of a procedure per result type,
    /// and the options and the audience of one announcement must not share a type.
    /// </summary>
    public class AnnouncementOptionResult: AnnouncementAudienceResult
    {
    }

    /// <summary>
    /// An announcement with every field of the form and its audience (Diocese.usp_Announcement_Manage ActionId 4). It is a type of its own because Dapper caches the reader of
    /// a procedure per result type, and the list and the single-row read of one procedure must not share a type.
    /// </summary>
    public class AnnouncementResult
    {
        /// <summary>
        /// Gets or sets the announcement identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the announcement text (plain text).
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day the announcement is shown.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the announcement is shown, or null for no end.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets whether the signed-in user wrote the announcement: only the author can edit or delete it.
        /// </summary>
        public bool IsAuthor { get; set; }

        /// <summary>
        /// Gets or sets who the announcement is posted to (code and name of each audience).
        /// </summary>
        public List<AnnouncementAudienceResult> Audiences { get; set; } = [];
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Announcement_Manage (an add returns the new id when positive).
    /// </summary>
    public enum AnnouncementSaveStatus
    {
        /// <summary>A title is already used by a live announcement of the diocese.</summary>
        TitleExists = -99,

        /// <summary>The signed-in user is not the author of the announcement.</summary>
        NotAuthor = -3,

        /// <summary>An audience is not one the diocese offers, or none was sent.</summary>
        AudienceInvalid = -2,

        /// <summary>The announcement is not a live diocese announcement of the diocese.</summary>
        NotFound = 0,

        /// <summary>The announcement was updated or deleted.</summary>
        Done = 1
    }
}
