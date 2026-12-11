namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Announcement
{
    /// <summary>
    /// The editable columns every announcement save sends (add and update). The diocese, the author and the audit columns are never part of the body: they come from the token.
    /// </summary>
    public class AnnouncementBaseDTO
    {
        /// <summary>
        /// Gets or sets the announcement title, unique among the diocese's announcements.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the announcement text. The Diocese form sends plain text; the service keeps only the rich-text allow-list (ConversionHelper.ToSafeRichText) before it is stored, because the Parish portal shows it as rich text.
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day the announcement is shown.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the announcement is shown (not before DateFrom), or null for no end.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets who the announcement is posted to: at least one code of the audience options (a positive role id, or -1 All, -3 Parish, -5 Diocese Ministries Head,
        /// -6 Parish Ministries Head), each once.
        /// </summary>
        public List<int> AudienceIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add an announcement. Bound from the request body of AnnouncementController.SaveAnnouncement.
    /// </summary>
    public class AnnouncementDTO: AnnouncementBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update an announcement: the editable columns plus the identifier. Bound from the request body of AnnouncementController.UpdateAnnouncement.
    /// </summary>
    public class AnnouncementUpdateDTO: AnnouncementBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the announcement to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the announcement list: paging, search (prefix of the title), sort (title, dateFrom, dateTo) and the optional date range of the "previous announcements" filter
    /// (both dates, or neither). Bound from the query string of AnnouncementController.GetAnnouncements.
    /// </summary>
    public class AnnouncementQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the start of the previous-announcements range, or null for the current announcements.
        /// </summary>
        public DateTime? FromDate { get; set; }

        /// <summary>
        /// Gets or sets the end of the previous-announcements range, or null for the current announcements.
        /// </summary>
        public DateTime? ToDate { get; set; }
    }
}
