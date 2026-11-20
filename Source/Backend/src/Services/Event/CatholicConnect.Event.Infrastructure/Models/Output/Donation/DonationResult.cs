namespace CatholicConnect.Event.Infrastructure.Models.Output.Donation
{
    /// <summary>
    /// One donation of an event as the Donations list shows it.
    /// </summary>
    public class DonationResult
    {
        /// <summary>
        /// Gets or sets the donation identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the donor name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payment type identifier (a row of the parish's Payment Type lookup).
        /// </summary>
        public int PaymentTypeId { get; set; }

        /// <summary>
        /// Gets or sets the payment type name.
        /// </summary>
        public string PaymentTypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the amount, in the currency of the event.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the donation date.
        /// </summary>
        public DateTime DonationDate { get; set; }

        /// <summary>
        /// Gets or sets when the donation was recorded (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One page of the donations of an event with the event header and the total amount of every donation of the event.
    /// </summary>
    public class DonationPage: PagedResult<DonationResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (every write is refused).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Donation module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the currency of the event (ISO 4217).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets today's date in the event's time zone (the latest date a donation may carry).
        /// </summary>
        public DateTime Today { get; set; }

        /// <summary>
        /// Gets or sets the total of every donation of the event.
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Gets or sets the total of the cash sponsorships of the event (an in-kind sponsor has no amount).
        /// </summary>
        public decimal SponsorshipAmount { get; set; }

        /// <summary>
        /// Gets or sets the funds raised: the donations received plus the cash sponsorships (a pledge is a promise and is not part of it).
        /// </summary>
        public decimal FundsRaised { get; set; }

        /// <summary>
        /// Gets or sets the fund raising target of the event, or null when it is not a fund raising event.
        /// </summary>
        public decimal? TargetAmount { get; set; }
    }

    /// <summary>
    /// The donation form: the event header, the donation (null for the blank add form) and the payment types of the parish.
    /// </summary>
    public class DonationFormResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the Donation module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the currency of the event (ISO 4217).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets today's date in the event's time zone (the latest date a donation may carry).
        /// </summary>
        public DateTime Today { get; set; }

        /// <summary>
        /// Gets or sets the donation, or null for the blank add form.
        /// </summary>
        public DonationResult? Donation { get; set; }

        /// <summary>
        /// Gets or sets the payment types (support data node 6) of the parish.
        /// </summary>
        public List<EventLookupResult> PaymentTypes { get; set; } = [];
    }

    /// <summary>
    /// The result codes of the procedures of phase 8 (script 117: donations, in-kind items and gifts); the numbers are those of the earlier phases where the meaning is
    /// the same. A write answers a ContentSaveResult whose Result is a new id, 1, or one of these codes.
    /// </summary>
    public enum DonationSaveStatus
    {
        /// <summary>The item name is already used by another item of the event.</summary>
        Exists = -1,

        /// <summary>The payment type is not a Payment Type of the parish.</summary>
        LookupInvalid = -2,

        /// <summary>The item has donor gifts and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The donation or gift date is in the future in the event's time zone.</summary>
        DateInvalid = -5,

        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The event already has the most in-kind items (200).</summary>
        Limit = -8,

        /// <summary>The module of the feature (Donation or In-Kind Gifts) is switched off in the event settings.</summary>
        ModuleDisabled = -9,

        /// <summary>The item is inactive and takes no new gift.</summary>
        ItemInactive = -28,

        /// <summary>The event, or the row, does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
