namespace CatholicConnect.Event.Infrastructure.Models.Input.Invitation
{
    /// <summary>
    /// Input DTO of an e-mail invitation to an event: the subject, the message and the recipients (1 to 50 e-mail addresses, each invited to the event at most once).
    /// The event is the eventId of the query string; the parish and the user who sends are never part of the request. Bound from the JSON body of
    /// InvitationController.SendInvitation.
    /// </summary>
    public class InvitationDTO
    {
        /// <summary>
        /// Gets or sets the subject (1 to 150 characters).
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the message (at most 2000 characters; plain text, encoded into the mail by the server), or null.
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the e-mail addresses of the recipients.
        /// </summary>
        public List<string> Recipients { get; set; } = [];
    }
}
