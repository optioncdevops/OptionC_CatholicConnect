namespace CatholicConnect.Event.Infrastructure.Models.Output.Event
{
    /// <summary>
    /// One row of the event list (Event.usp_Event_Manage ActionId 5): the narrowest base of the event results. The start and end are the wall clock of
    /// the time zone of the event, converted from UTC in SQL (date yyyy-MM-dd, time HH:mm).
    /// </summary>
    public class EventListResult
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the event name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the local start date, yyyy-MM-dd.
        /// </summary>
        public string StartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the local start time, HH:mm.
        /// </summary>
        public string StartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the local end date, yyyy-MM-dd.
        /// </summary>
        public string EndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the local end time, HH:mm.
        /// </summary>
        public string EndTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time zone of the event.
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the location.
        /// </summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the category.
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the status.
        /// </summary>
        public string StatusName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the status is Completed (the event is locked).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets the phase computed from the dates on the server clock: Ongoing, Upcoming or Past.
        /// </summary>
        public string Phase { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the event list with its summary (Event.usp_Event_Manage ActionId 5): the list columns plus the cover image, the checklist progress and the
    /// number of participants, all computed in SQL for the rows of the page only (the legacy event cards showed the same three).
    /// </summary>
    public class EventListSummaryResult: EventListResult
    {
        /// <summary>
        /// Gets or sets the identifier of the cover image (the image with the lowest order; the file is read through EventFile/GetEventImage), or null when the event has no image.
        /// </summary>
        public int? CoverImageId { get; set; }

        /// <summary>
        /// Gets or sets the number of checklist tasks of the event.
        /// </summary>
        public int ChecklistTotal { get; set; }

        /// <summary>
        /// Gets or sets the number of completed checklist tasks.
        /// </summary>
        public int ChecklistDone { get; set; }

        /// <summary>
        /// Gets or sets the number of participants: the attendees of the bookings that are not Cancelled.
        /// </summary>
        public int ParticipantCount { get; set; }
    }

    /// <summary>
    /// One image of an event (Event.usp_Event_Manage ActionId 4, second result set): its identifier, server-chosen file name and order.
    /// </summary>
    public class EventImageResult
    {
        /// <summary>
        /// Gets or sets the image identifier, used to fetch it (GetEventImage).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen file name (never a path).
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the order of the image; the lowest is the cover.
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// One event for the form and the view page (Event.usp_Event_Manage ActionId 4): the list columns plus everything of the event and its images.
    /// </summary>
    public class EventDetailResult: EventListResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the event is archived (hidden from the lists and read only until it is restored).
        /// </summary>
        public bool IsArchived { get; set; }

        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mode: 0 Offline, 1 Online.
        /// </summary>
        public int ModeOfEvent { get; set; }

        /// <summary>
        /// Gets or sets the number of participants.
        /// </summary>
        public int NumberOfParticipants { get; set; }

        /// <summary>
        /// Gets or sets the tags text, or null.
        /// </summary>
        public string? Tags { get; set; }

        /// <summary>
        /// Gets or sets the meeting link of an online event, or null.
        /// </summary>
        public string? MeetingLink { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is a fund-raising event.
        /// </summary>
        public bool IsFundRaising { get; set; }

        /// <summary>
        /// Gets or sets the fund-raising target, or null.
        /// </summary>
        public decimal? TargetAmount { get; set; }

        /// <summary>
        /// Gets or sets the currency of the target (a three-letter code).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is shared globally.
        /// </summary>
        public bool IsGlobalShare { get; set; }

        /// <summary>
        /// Gets or sets the location identifier.
        /// </summary>
        public int LocationId { get; set; }

        /// <summary>
        /// Gets or sets the category identifier.
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the event type identifier, or null.
        /// </summary>
        public int? EventTypeId { get; set; }

        /// <summary>
        /// Gets or sets the name of the event type, or null.
        /// </summary>
        public string? EventTypeName { get; set; }

        /// <summary>
        /// Gets or sets the status identifier.
        /// </summary>
        public int StatusId { get; set; }

        /// <summary>
        /// Gets or sets the coordinator (user) identifier.
        /// </summary>
        public int CoordinatorUserId { get; set; }

        /// <summary>
        /// Gets or sets the name of the coordinator.
        /// </summary>
        public string CoordinatorName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first greeting, or null.
        /// </summary>
        public string? Greeting1 { get; set; }

        /// <summary>
        /// Gets or sets the second greeting, or null.
        /// </summary>
        public string? Greeting2 { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen file name of the organizer logo, or null (the image is fetched with GetOrganizerLogo).
        /// </summary>
        public string? OrganizerLogoFileName { get; set; }

        /// <summary>
        /// Gets or sets the images of the event, cover first.
        /// </summary>
        public List<EventImageResult> Images { get; set; } = [];
    }

    /// <summary>
    /// The identifier and the name of a lookup row of the event form (locations, categories, event types): the narrowest base of the lookup results.
    /// </summary>
    public class EventLookupResult
    {
        /// <summary>
        /// Gets or sets the support data row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One status of the event form: a lookup row that tells whether it is the system status Completed.
    /// </summary>
    public class EventStatusOptionResult: EventLookupResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether this is the Completed status (SystemKey 1).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets the life-cycle key of the status: 1 Completed, 2 Planned, 3 Ongoing, 4 Cancelled (script 151), or null for a status the parish added. Planned and Ongoing follow the dates of the event.
        /// </summary>
        public int? SystemKey { get; set; }
    }

    /// <summary>
    /// One coordinator candidate (Event.usp_Event_Manage ActionId 8): an active user of the parish.
    /// </summary>
    public class CoordinatorResult: EventLookupResult
    {
        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the event form (Event.usp_Event_Manage ActionId 9): each lookup is bounded to 500 rows and ordered by name.
    /// </summary>
    public class EventOptionsResult
    {
        /// <summary>
        /// Gets or sets the locations of the parish.
        /// </summary>
        public List<EventLookupResult> Locations { get; set; } = [];

        /// <summary>
        /// Gets or sets the categories of the parish.
        /// </summary>
        public List<EventLookupResult> Categories { get; set; } = [];

        /// <summary>
        /// Gets or sets the event types of the parish.
        /// </summary>
        public List<EventLookupResult> EventTypes { get; set; } = [];

        /// <summary>
        /// Gets or sets the statuses of the parish.
        /// </summary>
        public List<EventStatusOptionResult> Statuses { get; set; } = [];

        /// <summary>
        /// Gets or sets the names of the time zones the server knows.
        /// </summary>
        public List<string> TimeZones { get; set; } = [];

        /// <summary>
        /// Gets or sets the active currencies an event can use.
        /// </summary>
        public List<CurrencyOptionResult> Currencies { get; set; } = [];

        /// <summary>
        /// Gets or sets the currency a new event of the organization starts with.
        /// </summary>
        public string DefaultCurrencyCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// The funds of an event, the one meaning every page uses (QueryText.EventFunds): the donations received, the cash sponsorships and the fund raising target.
    /// </summary>
    public class EventFundsResult
    {
        /// <summary>
        /// Gets or sets the total of the donations received.
        /// </summary>
        public decimal DonationAmount { get; set; }

        /// <summary>
        /// Gets or sets the total of the cash sponsorships (an in-kind sponsor has no amount).
        /// </summary>
        public decimal SponsorshipAmount { get; set; }

        /// <summary>
        /// Gets or sets the fund raising target of the event, or null when it is not a fund raising event.
        /// </summary>
        public decimal? TargetAmount { get; set; }
    }

    /// <summary>
    /// One currency of a select (Event.Currency): the code and its English name.
    /// </summary>
    public class CurrencyOptionResult
    {
        /// <summary>
        /// Gets or sets the ISO 4217 code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the English name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the event actions that change data (Event.usp_Event_Manage ActionId 1, 2, 3, 6 and 7).
    /// </summary>
    public class EventSaveResult
    {
        /// <summary>
        /// Gets or sets the result: the new identifier after an add (positive), 1 after another change, or an EventSaveStatus (0 is NotFound).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of the event, image and setting procedures (an add returns the new id when positive).
    /// </summary>
    public enum EventSaveStatus
    {
        /// <summary>An event of the parish already has this name.</summary>
        NameExists = -1,

        /// <summary>A lookup row (location, category, event type or status) is not of the parish or of its node.</summary>
        LookupInvalid = -2,

        /// <summary>The coordinator is not an active user of the parish.</summary>
        CoordinatorInvalid = -3,

        /// <summary>The event is in use by a later phase and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The time zone is unknown, the end is before the start, or the start is in the past.</summary>
        DateInvalid = -5,

        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The event cannot be completed before it has started.</summary>
        NotStarted = -7,

        /// <summary>The event already has the most images.</summary>
        ImageLimit = -8,

        /// <summary>The event has started: only an upcoming event can be edited or deleted (set by the service, not by the procedure).</summary>
        NotUpcoming = -9,

        /// <summary>The currency is not an active currency.</summary>
        CurrencyInvalid = -10,

        /// <summary>The currency cannot change: the event already has donations, pledges or bookings.</summary>
        CurrencyLocked = -11,

        /// <summary>The event cannot be set to Ongoing before it has started.</summary>
        OngoingNotStarted = -12,

        /// <summary>The event is archived: it is read only until it is restored.</summary>
        Archived = -13,

        /// <summary>The event does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
