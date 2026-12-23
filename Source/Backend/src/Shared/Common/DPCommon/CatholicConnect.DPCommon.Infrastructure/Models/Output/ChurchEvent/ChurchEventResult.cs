namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.ChurchEvent
{
    /// <summary>
    /// The columns every answer of an event shows, and on their own a related event of GetEventById (dbo.usp_ChurchEvent_Manage ActionId 4, sixth result set). The dates are
    /// text on the wire: yyyy-MM-dd (the procedure formats them).
    /// </summary>
    public class ChurchEventSummaryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day as yyyy-MM-dd.</summary>
        public string StartDate { get; set; } = string.Empty;

        /// <summary>Gets or sets the last day as yyyy-MM-dd.</summary>
        public string EndDate { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the event list (dbo.usp_ChurchEvent_Manage ActionId 5): the summary and the list columns. TimeFrom and TimeTo are HH:mm, PublishAt ISO 8601 UTC ending in Z.
    /// </summary>
    public class ChurchEventListResult: ChurchEventSummaryResult
    {
        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event lasts all day.</summary>
        public bool IsAllDay { get; set; }

        /// <summary>Gets or sets the start time as HH:mm, or null.</summary>
        public string? TimeFrom { get; set; }

        /// <summary>Gets or sets the end time as HH:mm, or null.</summary>
        public string? TimeTo { get; set; }

        /// <summary>Gets or sets the recurrence: 0 none, 1 weekly, 2 monthly on the day of the month, 3 monthly on the weekday (the first Friday).</summary>
        public int Recurrence { get; set; }

        /// <summary>Gets or sets the venue name, or null.</summary>
        public string? VenueName { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Published, 3 Archived.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the publish instant (ISO 8601 UTC, ending in Z).</summary>
        public string PublishAt { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event is featured.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is a diocese event (read only in the Parish portal).</summary>
        public bool IsDiocese { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change the event (its own scope and Read/Write on the feature).</summary>
        public bool IsEditable { get; set; }

        /// <summary>Gets or sets a value indicating whether the event has a banner.</summary>
        public bool HasBanner { get; set; }
    }

    /// <summary>
    /// The event of GetEventById (dbo.usp_ChurchEvent_Manage ActionId 4, first result set): the list columns and every other column of the form and the view. It has its own
    /// type so that the list call and the by-id call of the procedure never share a cached Dapper command setup.
    /// </summary>
    public class ChurchEventResult: ChurchEventListResult
    {
        /// <summary>Gets or sets the parish of a parish event, or null for a diocese event.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the schedule note, or null.</summary>
        public string? ScheduleNote { get; set; }

        /// <summary>Gets or sets the address, or null.</summary>
        public string? Address { get; set; }

        /// <summary>Gets or sets the map link, or null.</summary>
        public string? MapUrl { get; set; }

        /// <summary>Gets or sets the online meeting link, or null.</summary>
        public string? OnlineMeetingUrl { get; set; }

        /// <summary>Gets or sets the last day a repeating event may occur on as yyyy-MM-dd, or null.</summary>
        public string? RecurrenceUntil { get; set; }

        /// <summary>Gets or sets the short description (plain text).</summary>
        public string ShortDescription { get; set; } = string.Empty;

        /// <summary>Gets or sets the description (sanitized rich text).</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether registration is required.</summary>
        public bool IsRegistrationRequired { get; set; }

        /// <summary>Gets or sets the registration link, or null.</summary>
        public string? RegistrationUrl { get; set; }

        /// <summary>Gets or sets the registration deadline as yyyy-MM-dd, or null.</summary>
        public string? RegistrationDeadline { get; set; }

        /// <summary>Gets or sets the cost text, or null.</summary>
        public string? CostInfo { get; set; }

        /// <summary>Gets or sets the contact name, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact phone, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the expiry instant (ISO 8601 UTC, ending in Z), or null.</summary>
        public string? ExpiresAt { get; set; }

        /// <summary>Gets or sets the original name of the banner, or null.</summary>
        public string? BannerOriginalName { get; set; }

        /// <summary>Gets or sets a value indicating whether a diocese event reaches every parish.</summary>
        public bool AllParishes { get; set; }
    }

    /// <summary>
    /// An identifier and a name: a target parish, an audience role, or a parish or role of the options.
    /// </summary>
    public class ChurchEventLookupResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A category of the options: system categories (offered in every diocese) are read only.
    /// </summary>
    public class ChurchEventCategoryOptionResult: ChurchEventLookupResult
    {
        /// <summary>Gets or sets a value indicating whether the category is a system category.</summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// A gallery image or the flyer of an event (the bytes are served by GetFile).
    /// </summary>
    public class ChurchEventFileResult
    {
        /// <summary>Gets or sets the identifier of the file.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 1 gallery image, 2 flyer.</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the original file name.</summary>
        public string OriginalName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Gets or sets the order inside its kind.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// The answer of GetEventById: the event, its target parishes (Diocese portal), its audience roles, its files and up to five related events in one call.
    /// </summary>
    public class ChurchEventDetailResult
    {
        /// <summary>Gets or sets the event.</summary>
        public ChurchEventResult Item { get; set; } = new();

        /// <summary>Gets or sets the target parishes of a diocese event (empty for all parishes, a parish event, or a Parish portal caller).</summary>
        public List<ChurchEventLookupResult> Parishes { get; set; } = [];

        /// <summary>Gets or sets the audience roles (empty: every user of the scope).</summary>
        public List<ChurchEventLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the gallery images and the flyer.</summary>
        public List<ChurchEventFileResult> Files { get; set; } = [];

        /// <summary>Gets or sets up to five other visible, live, upcoming events of the same category, nearest first.</summary>
        public List<ChurchEventSummaryResult> Related { get; set; } = [];
    }

    /// <summary>
    /// The answer of GetEventOptions: the categories, the roles and (Diocese portal) the parishes the form offers.
    /// </summary>
    public class ChurchEventOptionsResult
    {
        /// <summary>Gets or sets the categories offered to the diocese.</summary>
        public List<ChurchEventCategoryOptionResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the audience roles offered by the portal.</summary>
        public List<ChurchEventLookupResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the live main parishes of the diocese (Diocese portal; empty for the Parish portal).</summary>
        public List<ChurchEventLookupResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// One occurrence of a visible published event inside the calendar range (dbo.usp_ChurchEvent_Manage ActionId 11): a recurring event has one row per repetition. The days are
    /// yyyy-MM-dd, the times HH:mm.
    /// </summary>
    public class ChurchEventOccurrenceResult
    {
        /// <summary>Gets or sets the event the occurrence belongs to.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the title of the event.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the category of the event.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of the occurrence as yyyy-MM-dd.</summary>
        public string OccurrenceStart { get; set; } = string.Empty;

        /// <summary>Gets or sets the last day of the occurrence as yyyy-MM-dd (the event's length after OccurrenceStart).</summary>
        public string OccurrenceEnd { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event lasts all day.</summary>
        public bool IsAllDay { get; set; }

        /// <summary>Gets or sets the start time as HH:mm, or null.</summary>
        public string? TimeFrom { get; set; }

        /// <summary>Gets or sets the end time as HH:mm, or null.</summary>
        public string? TimeTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is a diocese event.</summary>
        public bool IsDiocese { get; set; }
    }

    /// <summary>
    /// The outcome row of the insert, update and delete actions of dbo.usp_ChurchEvent_Manage.
    /// </summary>
    public class ChurchEventSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an insert or a file add (positive), 1 after an update or delete, or a ChurchEventSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the remove-file action (dbo.usp_ChurchEvent_Manage ActionId 8): the result and the stored file the service deletes.
    /// </summary>
    public class ChurchEventFileRemoveResult: ChurchEventSaveResult
    {
        /// <summary>Gets or sets the stored name of the removed file, or null.</summary>
        public string? StoredName { get; set; }
    }

    /// <summary>
    /// The outcome row of the add-file and set-banner actions (dbo.usp_ChurchEvent_Manage ActionIds 7 and 10): the result and the replaced flyer or the replaced or removed banner
    /// the service deletes.
    /// </summary>
    public class ChurchEventFileReplaceResult: ChurchEventSaveResult
    {
        /// <summary>Gets or sets the stored name of the replaced file, or null.</summary>
        public string? PreviousStoredName { get; set; }
    }

    /// <summary>
    /// A stored file of a visible event (dbo.usp_ChurchEvent_Manage ActionId 9): the name under the Events folder, the original name and the content type.
    /// </summary>
    public class ChurchEventStoredFileResult
    {
        /// <summary>Gets or sets the stored file name.</summary>
        public string StoredName { get; set; } = string.Empty;

        /// <summary>Gets or sets the original file name.</summary>
        public string? OriginalName { get; set; }

        /// <summary>Gets or sets the content type.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result codes of dbo.usp_ChurchEvent_Manage (an insert or a file add returns the new id when positive); the values are those of News.
    /// </summary>
    public enum ChurchEventSaveStatus
    {
        /// <summary>The event has 20 gallery images.</summary>
        TooManyFiles = -8,

        /// <summary>A target parish is not a live main parish of the diocese, or a diocese event has no target parish and is not for all parishes.</summary>
        ParishInvalid = -7,

        /// <summary>An audience role is not offered by the portal.</summary>
        RoleInvalid = -6,

        /// <summary>The category is not a live system category or one of the diocese.</summary>
        CategoryInvalid = -5,

        /// <summary>The event is not one the caller may change (another scope, deleted, missing, or no Read/Write right), or a removal found no file.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
