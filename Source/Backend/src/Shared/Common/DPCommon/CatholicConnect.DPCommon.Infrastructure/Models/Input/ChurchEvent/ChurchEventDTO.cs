namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.ChurchEvent
{
    /// <summary>
    /// Input DTO to add an event (Diocese and Parish portals). Bound from the JSON body of SaveEvent. The diocese, the parish, the author of the row and the right come from the
    /// token, never from this body; the Parish portal ignores AllParishes and ParishIds (a parish event reaches its own parish only). The service clears the values a choice
    /// switches off: the times of an all-day event, the repeat end of a one-off event, the registration link and deadline of an event without registration.
    /// </summary>
    public class ChurchEventDTO
    {
        /// <summary>Gets or sets the category (a live system category or one of the diocese).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the title (required, at most 200 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day as yyyy-MM-dd (required).</summary>
        public string StartDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the last day as yyyy-MM-dd (required; on or after StartDate and at most 31 days after it).</summary>
        public string EndDate { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event lasts all day (no times).</summary>
        public bool IsAllDay { get; set; }

        /// <summary>Gets or sets the start time as HH:mm, or null.</summary>
        public string? TimeFrom { get; set; }

        /// <summary>Gets or sets the end time as HH:mm, or null (after TimeFrom on a one-day event).</summary>
        public string? TimeTo { get; set; }

        /// <summary>Gets or sets the schedule note ("Doors 5:45 / Dinner 6:45"), or null (at most 200 characters).</summary>
        public string? ScheduleNote { get; set; }

        /// <summary>Gets or sets the venue name, or null (at most 200 characters).</summary>
        public string? VenueName { get; set; }

        /// <summary>Gets or sets the address, or null (at most 500 characters).</summary>
        public string? Address { get; set; }

        /// <summary>Gets or sets the absolute http or https map link, or null.</summary>
        public string? MapUrl { get; set; }

        /// <summary>Gets or sets the absolute http or https online meeting link, or null.</summary>
        public string? OnlineMeetingUrl { get; set; }

        /// <summary>Gets or sets the recurrence: 0 none, 1 weekly, 2 monthly on the day of the month, 3 monthly on the weekday (the first Friday).</summary>
        public int Recurrence { get; set; }

        /// <summary>Gets or sets the last day a repeating event may occur on as yyyy-MM-dd (required when Recurrence is above 0: after StartDate, at most one year after it).</summary>
        public string? RecurrenceUntil { get; set; }

        /// <summary>Gets or sets the short description (required, at most 500 characters, plain text).</summary>
        public string ShortDescription { get; set; } = string.Empty;

        /// <summary>Gets or sets the description: rich text, sanitized by the service before it is saved (at most 100,000 characters after sanitizing).</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether registration is required.</summary>
        public bool IsRegistrationRequired { get; set; }

        /// <summary>Gets or sets the absolute http or https registration link, or null (kept only when registration is required).</summary>
        public string? RegistrationUrl { get; set; }

        /// <summary>Gets or sets the registration deadline as yyyy-MM-dd, or null (not after StartDate; kept only when registration is required).</summary>
        public string? RegistrationDeadline { get; set; }

        /// <summary>Gets or sets the cost text, or null (at most 500 characters).</summary>
        public string? CostInfo { get; set; }

        /// <summary>Gets or sets the contact name, or null (at most 150 characters).</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null (a valid e-mail address of at most 256 characters).</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact phone, or null (at most 30 characters).</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Archived.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the instant the event is published from (ISO 8601, UTC; required).</summary>
        public DateTimeOffset? PublishAt { get; set; }

        /// <summary>Gets or sets the instant the event expires at (ISO 8601, UTC; after PublishAt), or null for no end.</summary>
        public DateTimeOffset? ExpiresAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese event reaches every parish of the diocese (Diocese portal only).</summary>
        public bool AllParishes { get; set; }

        /// <summary>Gets or sets the target parishes of a diocese event when AllParishes is false (Diocese portal only).</summary>
        public List<int> ParishIds { get; set; } = [];

        /// <summary>Gets or sets the audience roles; none means every user of the scope.</summary>
        public List<int> RoleIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to update an event: the same values plus the identifier. Bound from the JSON body of UpdateEvent.
    /// </summary>
    public class ChurchEventUpdateDTO: ChurchEventDTO
    {
        /// <summary>Gets or sets the identifier of the event to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the event list: the shared paging, search (prefix of the title) and sort (startDate, title, status, publishAt) and the filters. Bound from the query string of
    /// GetEventList.
    /// </summary>
    public class ChurchEventQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category to list, or null for all.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the status to list (1 Draft, 2 Published, 3 Archived), or null for all.</summary>
        public int? Status { get; set; }

        /// <summary>Gets or sets the featured filter, or null for all.</summary>
        public bool? IsFeatured { get; set; }

        /// <summary>Gets or sets the source of the Parish portal list: 0 all, 1 the own parish, 2 the diocese; null is all (ignored by the Diocese portal).</summary>
        public int? Source { get; set; }

        /// <summary>Gets or sets the time filter: 0 all, 1 upcoming (the end or the repeat end is today or later), 2 past; null is all.</summary>
        public int? When { get; set; }
    }

    /// <summary>
    /// Query of the calendar: the first and the last day (yyyy-MM-dd, at most 62 days apart) and an optional category. Bound from the query string of GetEventCalendar.
    /// </summary>
    public class ChurchEventCalendarQueryDTO
    {
        /// <summary>Gets or sets the first day of the range as yyyy-MM-dd (required).</summary>
        public string FromDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the last day of the range as yyyy-MM-dd (required; on or after FromDate, at most 62 days after it).</summary>
        public string ToDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the category to show, or null for all.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// Input DTO of the banner upload: the event and one PNG or JPEG image of at most 5 MB. Bound from the multipart form of UploadBanner.
    /// </summary>
    public class ChurchEventBannerUploadDTO
    {
        /// <summary>Gets or sets the identifier of the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the image (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// Input DTO of a file upload: the event, the kind (1 gallery image: PNG or JPEG of at most 5 MB; 2 flyer: PNG, JPEG or PDF of at most 10 MB) and the file. Bound from the
    /// multipart form of UploadFile.
    /// </summary>
    public class ChurchEventFileUploadDTO: ChurchEventBannerUploadDTO
    {
        /// <summary>Gets or sets the kind: 1 gallery image, 2 flyer.</summary>
        public int Kind { get; set; }
    }

    /// <summary>
    /// The stored file the service hands to the repository after it saved the bytes: the event, the kind, the names, the content type and the size (never a value of the
    /// client: the stored name and the content type are chosen by the server from the file's signature).
    /// </summary>
    public class ChurchEventFileStoreDTO
    {
        /// <summary>Gets or sets the identifier of the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the kind (ChurchEventFileKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the original file name, without a folder.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-chosen file name under the Events folder.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type taken from the signature.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }
}
