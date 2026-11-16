namespace CatholicConnect.Parish.Infrastructure.Models.Output.Announcement
{
    /// <summary>
    /// The columns of an announcement the grid and the form share.
    /// </summary>
    public class AnnouncementBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day the announcement is shown.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day the announcement is shown, or null for no end.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the announcement is the diocese's (read only in the parish).</summary>
        public bool IsDiocese { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change or delete it (an announcement of the parish the caller wrote).</summary>
        public bool CanEdit { get; set; }
    }

    /// <summary>
    /// One row of the announcement grid (Parish.usp_Announcement_Manage ActionId 5).
    /// </summary>
    public class AnnouncementListResult: AnnouncementBaseResult
    {
        /// <summary>Gets or sets the names of the audience, separated by ", ", or null.</summary>
        public string? PostTo { get; set; }
    }

    /// <summary>
    /// One announcement for the form or the view (Parish.usp_Announcement_Manage ActionId 4): the shared columns, the content, the author and the audience.
    /// </summary>
    public class AnnouncementResult: AnnouncementBaseResult
    {
        /// <summary>Gets or sets the content.</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the author, or null.</summary>
        public string? AuthorName { get; set; }

        /// <summary>Gets or sets the audience: the identifier and the name of each.</summary>
        public List<LookupResult> Audiences { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_Announcement_Manage.
    /// </summary>
    public class AnnouncementSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or an AnnouncementSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Announcement_Manage.
    /// </summary>
    public enum AnnouncementSaveStatus
    {
        /// <summary>The parish has a live announcement with the title.</summary>
        Exists = -99,

        /// <summary>The caller is neither the author of the announcement nor the Pastor.</summary>
        NotAuthor = -7,

        /// <summary>The audience is empty or holds one a parish may not address.</summary>
        AudienceInvalid = -5,

        /// <summary>Not found (the parish is gone, or the row is not a live announcement of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
