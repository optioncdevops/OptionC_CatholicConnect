namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of one event card of the dashboard (the legacy Ongoing Events and Upcoming Events columns): the event, its funds, its checklist progress and the
    /// sponsors and speakers shown on it. The columns come from the sixth result set of Event.usp_Dashboard_Get; the two lists are filled from the seventh and eighth.
    /// </summary>
    public class DashboardCardResult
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
        /// Gets or sets the phase of the event: Ongoing or Upcoming.
        /// </summary>
        public string Phase { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start of the event in its own time zone.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the end of the event in its own time zone.
        /// </summary>
        public DateTime EndsAt { get; set; }

        /// <summary>
        /// Gets or sets the name of the location of the event.
        /// </summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the event type, or an empty text when the event has none.
        /// </summary>
        public string EventTypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is a fund raising event.
        /// </summary>
        public bool IsFundRaising { get; set; }

        /// <summary>
        /// Gets or sets the funds the event aims at, or null when it is not a fund raising event.
        /// </summary>
        public decimal? TargetAmount { get; set; }

        /// <summary>
        /// Gets or sets the sum of the donations received for the event.
        /// </summary>
        public decimal CollectedAmount { get; set; }

        /// <summary>
        /// Gets or sets the currency code of the event.
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the cover image (the first image of the event), or null when the event has no image.
        /// </summary>
        public int? CoverImageId { get; set; }

        /// <summary>
        /// Gets or sets the number of checklist tasks of the event.
        /// </summary>
        public int ChecklistTotal { get; set; }

        /// <summary>
        /// Gets or sets the number of checklist tasks of the event that are completed.
        /// </summary>
        public int ChecklistDone { get; set; }

        /// <summary>
        /// Gets or sets the sponsors of the event, title sponsors first (at most ten).
        /// </summary>
        public List<DashboardCardSponsorResult> Sponsors { get; set; } = [];

        /// <summary>
        /// Gets or sets the speakers of the event (at most ten).
        /// </summary>
        public List<DashboardCardSpeakerResult> Speakers { get; set; } = [];
    }
}
