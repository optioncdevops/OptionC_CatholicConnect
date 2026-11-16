namespace CatholicConnect.Unified.EventPortal
{
    /// <summary>
    /// Typed binding of the "EventPortal" configuration section: the public address of the event portal that the share links and the invitation mails of the Event
    /// service point to (the registration page and the invitation landing page are built on it).
    /// </summary>
    public class EventPortalSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "EventPortal";

        /// <summary>
        /// Gets or sets the public address of the event portal (EventPortal:PublicBaseUrl), for example "https://events.example.org/". The value differs per
        /// environment and is not a secret; it is trimmed, and an empty value means no link can be built (the service logs it and answers an internal error).
        /// </summary>
        public string PublicBaseUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether a participant must verify the e-mail address before booking (EventPortal:RequireVerifiedEmail). False by
        /// default: while mail sending is off nobody could receive a code (decision P5-3 of Event phase 5); turn it on together with mail.
        /// </summary>
        public bool RequireVerifiedEmail { get; set; }
    }
}
