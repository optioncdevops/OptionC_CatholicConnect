namespace CatholicConnect.Event.Infrastructure.Models.Input.EventSetting
{
    /// <summary>
    /// Input DTO of the module switches of an event (Event Basic Info is always on and not stored). Bound from the JSON body of
    /// EventSettingController.UpdateEventSetting; the event is the eventId of the query string.
    /// </summary>
    public class EventSettingDTO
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
        /// Gets or sets a value indicating whether the Discounts module is on (locked while the event is Completed).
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
}
