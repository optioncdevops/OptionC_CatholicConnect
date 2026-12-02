namespace CatholicConnect.Event.Application.Contracts.PublicLink
{
    /// <summary>
    /// Contract of the protector of the public event links: the registration and sharing addresses carry an encrypted token of the event identifier, never the identifier itself.
    /// </summary>
    public interface IPublicLinkProtector
    {
        /// <summary>
        /// Encrypts an event identifier into the text of a public link.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the registration, sharing and invitation addresses of an event.
        /// Request Flow: InvitationService -> IPublicLinkProtector.Protect().
        /// Validation Details: None.
        /// Business Logic: The token is URL safe, authenticated and decrypts only on the server that made it (ASP.NET Data Protection key ring).
        /// Response Details: The token text.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The encrypted, URL safe token.</returns>
        string Protect(int eventId);

        /// <summary>
        /// Decrypts the text of a public link back into an event identifier.
        /// </summary>
        /// <remarks>
        /// Purpose: Open the landing page of an event from its address.
        /// Request Flow: PublicEventService.ResolveLinkAsync() -> IPublicLinkProtector.Unprotect().
        /// Validation Details: None; a token that is empty, altered or not made by this server is simply not valid.
        /// Business Logic: Never throws for a bad token.
        /// Response Details: The event identifier, or null when the token is not valid.
        /// </remarks>
        /// <param name="token">The token of the link.</param>
        /// <returns>The event identifier, or null.</returns>
        int? Unprotect(string token);
    }
}
