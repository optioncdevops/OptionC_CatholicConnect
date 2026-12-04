namespace CatholicConnect.Event.Infrastructure.Models.Input.Event
{
    /// <summary>
    /// Query of the event list: the shared paging, search (prefix of the name) and sort values plus the tab. Bound from the query string of
    /// EventController.GetEvents. The sort names are name, startsAt, endsAt, location and status.
    /// </summary>
    public class EventQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the tab: 0 All, 1 Ongoing, 2 Upcoming, 3 Past (computed from the dates on the server clock, never from the status).
        /// </summary>
        public int Tab { get; set; }
    }

    /// <summary>
    /// Query of the coordinator list: the shared paging and search values (prefix of the first or last name). Bound from the query string of
    /// EventController.GetCoordinators.
    /// </summary>
    public class CoordinatorQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The status of an event: the narrowest base of the event input DTOs. Bound from the JSON body of EventController.UpdateEventStatus.
    /// </summary>
    public class EventStatusDTO
    {
        /// <summary>
        /// Gets or sets the status (a row of node 4 of the parish's support data).
        /// </summary>
        public int StatusId { get; set; }
    }

    /// <summary>
    /// Input DTO to add or update an event. The parish and the user are never part of the request (they come from the token). The start and end are
    /// the wall clock of the time zone of the event as text (date yyyy-MM-dd, time HH:mm); the procedure converts them to UTC. Bound from the JSON body of
    /// EventController.SaveEvent and UpdateEvent.
    /// </summary>
    public class EventDTO: EventStatusDTO
    {
        /// <summary>
        /// Gets or sets the event name (1 to 50 characters, trimmed by the procedure).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description (1 to 500 characters).
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mode: 0 Offline, 1 Online.
        /// </summary>
        public int ModeOfEvent { get; set; }

        /// <summary>
        /// Gets or sets the number of participants (1 to 99999).
        /// </summary>
        public int NumberOfParticipants { get; set; }

        /// <summary>
        /// Gets or sets the tags text (at most 200 characters), or null.
        /// </summary>
        public string? Tags { get; set; }

        /// <summary>
        /// Gets or sets the start date, yyyy-MM-dd.
        /// </summary>
        public string StartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start time, HH:mm.
        /// </summary>
        public string StartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end date, yyyy-MM-dd.
        /// </summary>
        public string EndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end time, HH:mm.
        /// </summary>
        public string EndTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time zone of the event (a name of sys.time_zone_info, for example "Eastern Standard Time").
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is a fund-raising event.
        /// </summary>
        public bool IsFundRaising { get; set; }

        /// <summary>
        /// Gets or sets the fund-raising target (above 0 when the event is a fund-raiser), or null.
        /// </summary>
        public decimal? TargetAmount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is shared globally.
        /// </summary>
        public bool IsGlobalShare { get; set; }

        /// <summary>
        /// Gets or sets the currency of the event (a three-letter code of an active Event.Currency), or null: an add then uses the default currency of the organization and an update keeps the current one.
        /// </summary>
        public string? CurrencyCode { get; set; }

        /// <summary>
        /// Gets or sets the location (a row of node 1 of the parish's support data). Required for an offline event; optional for an online one (the
        /// procedure then uses the organization's "Online" location).
        /// </summary>
        public int? LocationId { get; set; }

        /// <summary>
        /// Gets or sets the meeting link of an online event (an http or https address of at most 500 characters; required when the mode is Online), or null.
        /// </summary>
        public string? MeetingLink { get; set; }

        /// <summary>
        /// Gets or sets the category (a row of node 2).
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the event type (a row of node 3), or null.
        /// </summary>
        public int? EventTypeId { get; set; }

        /// <summary>
        /// Gets or sets the coordinator (an active user of the parish).
        /// </summary>
        public int CoordinatorUserId { get; set; }
    }

    /// <summary>
    /// Input DTO of the greetings of an event (at most 200 characters each). Bound from the JSON body of EventController.UpdateGreetings.
    /// </summary>
    public class EventGreetingsDTO
    {
        /// <summary>
        /// Gets or sets the first greeting, or null.
        /// </summary>
        public string? Greeting1 { get; set; }

        /// <summary>
        /// Gets or sets the second greeting, or null.
        /// </summary>
        public string? Greeting2 { get; set; }
    }
}
