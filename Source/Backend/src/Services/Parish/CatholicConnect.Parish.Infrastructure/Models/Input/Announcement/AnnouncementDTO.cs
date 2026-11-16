namespace CatholicConnect.Parish.Infrastructure.Models.Input.Announcement
{
    /// <summary>
    /// The columns every announcement save sends (add and update): the title (unique in the parish), the plain-text content, the days it is shown and the
    /// audience. The parish, the author and the role are the token's.
    /// </summary>
    public class AnnouncementBaseDTO
    {
        /// <summary>Gets or sets the title (required, at most 200 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the content (required, plain text, at most 20,000 characters).</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day the announcement is shown (required).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day the announcement is shown, or null to show it with no end (not before DateFrom).</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the audience: the options of GetAnnouncementOptions (one to twenty, each once).</summary>
        public List<int> AudienceIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add an announcement of the parish: the shared columns. Bound from the JSON body of AnnouncementController.SaveAnnouncement.
    /// </summary>
    public class AnnouncementDTO: AnnouncementBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update an announcement of the parish: the shared columns and the identifier (only the author or the Pastor may update it). Bound from the JSON body of
    /// AnnouncementController.UpdateAnnouncement.
    /// </summary>
    public class AnnouncementUpdateDTO: AnnouncementBaseDTO
    {
        /// <summary>Gets or sets the identifier of the announcement to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the announcements: the shared paging, search (prefix of the title) and sort (dateFrom, the default, latest first, or title), and an optional
    /// range of days (both or neither; without one the current announcements are listed). Bound from the query string of AnnouncementController.GetAnnouncements.
    /// </summary>
    public class AnnouncementQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the first day of the range, or null for the current announcements.</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day of the range, or null for the current announcements.</summary>
        public DateTime? ToDate { get; set; }
    }
}
