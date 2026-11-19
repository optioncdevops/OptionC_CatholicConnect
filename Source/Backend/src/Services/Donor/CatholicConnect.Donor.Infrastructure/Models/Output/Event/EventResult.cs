namespace CatholicConnect.Donor.Infrastructure.Models.Output.Event
{
    /// <summary>
    /// One row of the event list (Donor.usp_Event_Manage ActionId 5). StatusId is the shown status (an Active event past its end date is Completed).
    /// </summary>
    public class EventListResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the location.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event raises funds.</summary>
        public bool IsFundRaising { get; set; }

        /// <summary>Gets or sets the target amount.</summary>
        public decimal TargetAmount { get; set; }

        /// <summary>Gets or sets the shown status (1 to 4).</summary>
        public int StatusId { get; set; }

        /// <summary>Gets or sets the number of not-deleted items.</summary>
        public int ItemCount { get; set; }

        /// <summary>Gets or sets the number of images.</summary>
        public int ImageCount { get; set; }

        /// <summary>Gets or sets Overall Funds Raised: the counted donations of the event (Donor.fn_OrganizationDonation; script 025).</summary>
        public decimal RaisedAmount { get; set; }

        /// <summary>Gets or sets Donor Count: the distinct donors of the counted donations of the event (script 025).</summary>
        public int DonorCount { get; set; }

        /// <summary>Gets or sets In Kind Gifts: whether the event has an active, not-deleted item (script 025).</summary>
        public bool HasInKindItems { get; set; }

        /// <summary>Gets or sets Posted On: when the event was created (script 025).</summary>
        public DateTime PostedOn { get; set; }
    }

    /// <summary>
    /// One event of the event form in edit mode (Donor.usp_Event_Manage ActionId 4) with its items and images.
    /// </summary>
    public class EventDetailResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the start time, or null (never for a copied event).</summary>
        public TimeSpan? StartTime { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the end time, or null.</summary>
        public TimeSpan? EndTime { get; set; }

        /// <summary>Gets or sets the location.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the event raises funds.</summary>
        public bool IsFundRaising { get; set; }

        /// <summary>Gets or sets the target amount.</summary>
        public decimal TargetAmount { get; set; }

        /// <summary>Gets or sets the stored status (the form edits it).</summary>
        public int StatusId { get; set; }

        /// <summary>Gets or sets the shown status (an Active event past its end date is Completed).</summary>
        public int DisplayStatusId { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is a global share event.</summary>
        public bool IsGlobalShare { get; set; }

        /// <summary>Gets or sets when the event was created.</summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>Gets or sets the not-deleted items, by id.</summary>
        public List<EventItemResult> Items { get; set; } = [];

        /// <summary>Gets or sets the images, by sort order (shown through Event/GetImage).</summary>
        public List<EventImageResult> Images { get; set; } = [];
    }

    /// <summary>
    /// One in-kind item of an event.
    /// </summary>
    public class EventItemResult
    {
        /// <summary>Gets or sets the item.</summary>
        public int ItemId { get; set; }

        /// <summary>Gets or sets the item name.</summary>
        public string ItemName { get; set; } = string.Empty;

        /// <summary>Gets or sets the required quantity.</summary>
        public int RequiredQuantity { get; set; }

        /// <summary>Gets or sets the purpose, or null.</summary>
        public string? Purpose { get; set; }

        /// <summary>Gets or sets the first day the item is asked for, or null.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day the item is asked for, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the item is offered for donations and pledges.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One image of an event: its id and place; the file name is never returned.
    /// </summary>
    public class EventImageResult
    {
        /// <summary>Gets or sets the image.</summary>
        public int EventImageId { get; set; }

        /// <summary>Gets or sets the place of the image in the carousel.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// One event of the event picker (Donor.usp_Event_Manage ActionId 9): the organisation's fund-raising events.
    /// </summary>
    public class EventPickerResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the shown status.</summary>
        public int StatusId { get; set; }

        /// <summary>Gets or sets a value indicating whether the event is deleted (only with includeDeleted).</summary>
        public bool IsDeleted { get; set; }
    }

    /// <summary>
    /// The outcome of an event create, update or delete (Donor.usp_Event_Manage ActionId 1 to 3; the Application enum DonationOutcome).
    /// </summary>
    public class EventSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the event (0 when the write was refused on a create).</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// The outcome of an image add (Donor.usp_Event_Manage ActionId 6).
    /// </summary>
    public class EventImageSaveResult: EventSaveResult
    {
        /// <summary>Gets or sets the new image (0 when refused).</summary>
        public int EventImageId { get; set; }
    }

    /// <summary>
    /// The outcome of an image delete (Donor.usp_Event_Manage ActionId 7): the file the service deletes afterwards. Never sent to the client.
    /// </summary>
    public class EventImageDeleteResult: EventSaveResult
    {
        /// <summary>Gets or sets the file name of the deleted row, or null when refused.</summary>
        public string? FileName { get; set; }
    }
}
