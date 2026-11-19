namespace CatholicConnect.Donor.Infrastructure.Models.Output.EventSetting
{
    /// <summary>
    /// The columns the Admin event screens of the Event Settings controller share: the event, its name and its start date.
    /// </summary>
    public class AdminEventBaseResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the status (the stored one for an upcoming event, the shown one on Event Settings).</summary>
        public int StatusId { get; set; }
    }

    /// <summary>
    /// One row of Upcoming Events (Donor.usp_EventDonor_Manage ActionId 4): the event, its dates, Goal and Raised.
    /// </summary>
    public class UpcomingEventResult: AdminEventBaseResult
    {
        /// <summary>Gets or sets the end date.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets Goal: the event's target amount.</summary>
        public decimal GoalAmount { get; set; }

        /// <summary>Gets or sets Raised: the counted donations of the event (Donor.fn_OrganizationDonation).</summary>
        public decimal RaisedAmount { get; set; }
    }

    /// <summary>
    /// One row of Event Settings (ActionId 5): the event and its two switches (no settings row = Show and Default).
    /// </summary>
    public class EventSettingResult: AdminEventBaseResult
    {
        /// <summary>Gets or sets a value indicating whether donors see the raised amount (Show).</summary>
        public bool IsShowRaised { get; set; }

        /// <summary>Gets or sets a value indicating whether the event's own survey is used (Event), else the default survey.</summary>
        public bool IsEventSurvey { get; set; }
    }

    /// <summary>
    /// The answer of an Event Settings save (ActionId 6): the outcome and the number of rows saved.
    /// </summary>
    public class EventSettingSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the number of events whose switches were saved (0 when nothing was done).</summary>
        public int SavedCount { get; set; }
    }
}
