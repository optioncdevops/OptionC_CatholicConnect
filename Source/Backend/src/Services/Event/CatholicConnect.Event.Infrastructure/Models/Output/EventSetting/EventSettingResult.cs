namespace CatholicConnect.Event.Infrastructure.Models.Output.EventSetting
{
    /// <summary>
    /// The nine module switches of an event: the narrowest base of the setting results.
    /// </summary>
    public class EventSettingSwitchesResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the Checklist module is on.
        /// </summary>
        public bool ChecklistEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Budget module is on.
        /// </summary>
        public bool BudgetEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Donation module is on.
        /// </summary>
        public bool DonationEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the In-Kind Gifts module is on.
        /// </summary>
        public bool InKindGiftsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Registration Form (ticketing) module is on.
        /// </summary>
        public bool RegistrationFormEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Discounts module is on.
        /// </summary>
        public bool DiscountsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Sponsors module is on.
        /// </summary>
        public bool SponsorsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Speakers module is on.
        /// </summary>
        public bool SpeakersEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Photo Gallery module is on.
        /// </summary>
        public bool PhotoGalleryEnabled { get; set; }
    }

    /// <summary>
    /// The settings of one event (Event.usp_EventSetting_Manage ActionId 1): the switches and what the later menus need to know about the event.
    /// </summary>
    public class EventSettingResult: EventSettingSwitchesResult
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (the Discounts switch is locked).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is a fund-raising event.
        /// </summary>
        public bool IsFundRaising { get; set; }

        /// <summary>
        /// Gets or sets the mode of the event: 0 Offline, 1 Online.
        /// </summary>
        public int ModeOfEvent { get; set; }
    }
}
