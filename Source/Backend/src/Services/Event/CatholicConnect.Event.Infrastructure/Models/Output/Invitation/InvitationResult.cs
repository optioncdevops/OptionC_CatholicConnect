namespace CatholicConnect.Event.Infrastructure.Models.Output.Invitation
{
    /// <summary>
    /// One recipient of an invitation of an event as the history list shows it (Event.usp_Invitation_Manage ActionId 3): the e-mail, the subject and the date of the
    /// invitation, whether it was sent and when.
    /// </summary>
    public class InvitationResult
    {
        /// <summary>
        /// Gets or sets the recipient identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the invitation identifier.
        /// </summary>
        public int InvitationId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the subject of the invitation.
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status: 1 Not Sent (mail sending is off or the send failed), 2 Sent.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets when the mail was sent (UTC), or null.
        /// </summary>
        public DateTime? SentAt { get; set; }

        /// <summary>
        /// Gets or sets when the invitation was saved (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The outcome of SendInvitation: the new invitation, the number of recipients saved and the number the mail service sent.
    /// </summary>
    public class InvitationSendResult
    {
        /// <summary>
        /// Gets or sets the invitation identifier.
        /// </summary>
        public int InvitationId { get; set; }

        /// <summary>
        /// Gets or sets the number of recipients saved (duplicates of the request counted once).
        /// </summary>
        public int RecipientCount { get; set; }

        /// <summary>
        /// Gets or sets the number of mails the mail service sent (0 while mail sending is off).
        /// </summary>
        public int SentCount { get; set; }
    }

    /// <summary>
    /// The marketing page of an event: the event header and the links to share, built by the service from the public address of the event portal
    /// (EventPortal:PublicBaseUrl): the registration page, the invitation landing page, and the Facebook and Twitter share links of the registration page.
    /// </summary>
    public class ShareLinksResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets the address of the public registration page of the event.
        /// </summary>
        public string RegistrationUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the address of the public landing page an invitation links to.
        /// </summary>
        public string InvitationUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Facebook share link of the registration page.
        /// </summary>
        public string FacebookUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Twitter share link of the registration page.
        /// </summary>
        public string TwitterUrl { get; set; } = string.Empty;
    }
}
