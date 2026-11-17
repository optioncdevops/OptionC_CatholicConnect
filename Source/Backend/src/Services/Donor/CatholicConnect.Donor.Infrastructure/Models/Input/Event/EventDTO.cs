namespace CatholicConnect.Donor.Infrastructure.Models.Input.Event
{
    /// <summary>
    /// Input DTO of the event form fields that a create and an update share (Admin): the event fields the Donor screens read (EMS editor limits,
    /// PHASE.md 2.2) and the whole item list. The organisation and the creator come from the token, never from the body.
    /// </summary>
    public class EventBaseDTO
    {
        /// <summary>
        /// Gets or sets the event name (required, trimmed, at most 50; unique among the organisation's not-deleted events).
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description (required, at most 500).
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start date (required; not before today on a create).
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the start time (required, HH:mm:ss).
        /// </summary>
        public TimeSpan? StartTime { get; set; }

        /// <summary>
        /// Gets or sets the end date (required, not before the start date).
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets the end time (required; after the start time when the dates are equal).
        /// </summary>
        public TimeSpan? EndTime { get; set; }

        /// <summary>
        /// Gets or sets the location (required, at most 50).
        /// </summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event raises funds.
        /// </summary>
        public bool IsFundRaising { get; set; }

        /// <summary>
        /// Gets or sets the target amount (0 to 999,999,999.99, two decimals; greater than 0 for a fund-raising event; stored 0 otherwise).
        /// </summary>
        public decimal TargetAmount { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Planning, 2 Active, 3 Completed, 4 Suspended.
        /// </summary>
        public int StatusId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is a global share event.
        /// </summary>
        public bool IsGlobalShare { get; set; }

        /// <summary>
        /// Gets or sets the whole item list (0 to 50 rows, no name twice).
        /// </summary>
        public List<EventItemDTO> Items { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of an event create (Add Event): the shared fields; every item is new (no item id).
    /// </summary>
    public class EventCreateDTO: EventBaseDTO
    {
    }

    /// <summary>
    /// Input DTO of an event update: the form of the event to change. Items with an id are updated, items without one added, items of the event
    /// missing from the list removed (soft delete).
    /// </summary>
    public class EventUpdateDTO: EventBaseDTO
    {
        /// <summary>
        /// Gets or sets the event to change.
        /// </summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// One in-kind item of the event form.
    /// </summary>
    public class EventItemDTO
    {
        /// <summary>
        /// Gets or sets the item to change, or null for a new item.
        /// </summary>
        public int? ItemId { get; set; }

        /// <summary>
        /// Gets or sets the item name (required, trimmed, at most 50).
        /// </summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the required quantity (1 to 99,999).
        /// </summary>
        public int RequiredQuantity { get; set; }

        /// <summary>
        /// Gets or sets the purpose (at most 500, optional).
        /// </summary>
        public string? Purpose { get; set; }

        /// <summary>
        /// Gets or sets the first day the item is asked for, or null.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the item is asked for, or null (not before DateFrom).
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item is offered for donations and pledges.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Query DTO of the event list: paging, search on the name prefix, sortBy start (default, newest first), name or status, the shown status
    /// and the start-date range.
    /// </summary>
    public class EventQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the shown status listed (1 to 4), or null for all.
        /// </summary>
        public int? StatusId { get; set; }

        /// <summary>
        /// Gets or sets the first start date listed, or null.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last start date listed, or null (not before DateFrom).
        /// </summary>
        public DateTime? DateTo { get; set; }
    }

    /// <summary>
    /// Input DTO of an event image upload (multipart form fields "eventId" and "file"): a PNG or JPEG of at most 1 MB whose content matches its extension.
    /// </summary>
    public class EventImageDTO: ImageUploadDTO
    {
        /// <summary>
        /// Gets or sets the event the image belongs to.
        /// </summary>
        public int EventId { get; set; }
    }
}
