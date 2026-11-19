namespace CatholicConnect.Donor.Infrastructure.Models.Input.EventSetting
{
    /// <summary>
    /// Query DTO of the Upcoming Events list of the Admin's organisation (legacy get-upcoming-event-details with the organisation from the browser,
    /// defect 9): paging, search (event name prefix) and sort (start, the default, soonest first; name).
    /// </summary>
    public class UpcomingEventQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query DTO of the Event Settings list of the Admin's organisation (legacy GetAllevents with the organisation from the browser, defect 9):
    /// paging, search (event name prefix) and sort (name, the default; start).
    /// </summary>
    public class EventSettingQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The two switches of one event on Event Settings.
    /// </summary>
    public class EventSettingLineDTO
    {
        /// <summary>Gets or sets the event (a fund-raising, not-deleted event of the Admin's organisation).</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets a value indicating whether donors see the raised amount (legacy IsShow 1; Show).</summary>
        public bool IsShowRaised { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the event's own survey is used after a donation (legacy IsEventSurvey 1; Event), else the default survey (read by phase 5).</summary>
        public bool IsEventSurvey { get; set; }
    }

    /// <summary>
    /// Input DTO of an Event Settings save (legacy SaveEventFundstatus: positional comma lists in a GET, defects 10 and 18): a typed list of
    /// switches, one row per event.
    /// </summary>
    public class EventSettingSaveDTO
    {
        /// <summary>Gets or sets the switches (1 to 100 rows, an event once).</summary>
        public List<EventSettingLineDTO> Settings { get; set; } = [];
    }
}
