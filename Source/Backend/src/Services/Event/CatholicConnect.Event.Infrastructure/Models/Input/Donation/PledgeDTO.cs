namespace CatholicConnect.Event.Infrastructure.Models.Input.Donation
{
    /// <summary>
    /// The body of PublicEventController.Donate (Donate Now on the public event page): a pledge a visitor makes to a fund-raising event. Nothing is charged. The event is the
    /// only identifier; every other fact (the event is open, fund-raising and takes donations) is read by the procedure, never trusted from the request.
    /// </summary>
    public class PledgeDTO
    {
        /// <summary>
        /// Gets or sets the event the visitor pledges to.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the first name of the visitor.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the visitor.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address of the visitor (kept in lower case).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the pledged amount, in the currency of the event.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the optional message of the visitor.
        /// </summary>
        public string? Message { get; set; }
    }
}
