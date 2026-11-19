namespace CatholicConnect.Event.Infrastructure.Models.Output.Donation
{
    /// <summary>
    /// One pledge of the organiser's Pledges list (Event.DonationPledge).
    /// </summary>
    public class PledgeResult
    {
        /// <summary>
        /// Gets or sets the identifier of the pledge.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the first name of the visitor.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the visitor.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address of the visitor.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the pledged amount.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the message of the visitor, or null.
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets when the pledge was made (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The result codes of Event.usp_DonationPledge_Manage (script 141). A write answers a ContentSaveResult whose Result is a new id, 1, or one of these codes; the numbers are
    /// those of the donation procedures where the meaning is the same (-6 Completed, -9 module off).
    /// </summary>
    public enum PledgeSaveStatus
    {
        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The Donation module is switched off in the event settings.</summary>
        ModuleDisabled = -9,

        /// <summary>The event raises no funds, so it takes no pledge.</summary>
        NotFundRaising = -11,

        /// <summary>The same e-mail address already pledged to the event within the cooldown.</summary>
        TooSoon = -12,

        /// <summary>The event already has the most pledges one hour takes.</summary>
        TooMany = -13,

        /// <summary>The event, or the pledge, does not exist (or is not public, or is not of the parish).</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }

    /// <summary>
    /// One page of the pledges of an event with the header: the event name, the Completed state, the Donation switch, the currency and the total of every pledge of the event.
    /// The pledged total is a promise, not money received: it is not part of the donations total.
    /// </summary>
    public class PledgePage: PagedResult<PledgeResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (a pledge can no longer be deleted).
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
        /// Gets or sets the total of every pledge of the event (not only of the page).
        /// </summary>
        public decimal TotalAmount { get; set; }
    }
}
