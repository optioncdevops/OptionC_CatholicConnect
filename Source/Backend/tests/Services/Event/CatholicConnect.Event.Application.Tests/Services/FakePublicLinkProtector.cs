namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPublicLinkProtector: the token of an event is "token" followed by its identifier, so a test can read the address it builds.
    /// </summary>
    public sealed class FakePublicLinkProtector: Contracts.PublicLink.IPublicLinkProtector
    {
        /// <summary>
        /// Makes the fake token of an event.
        /// </summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The text "token" and the identifier.</returns>
        public string Protect(int eventId)
        {
            return "token" + eventId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Reads the identifier back from a fake token.
        /// </summary>
        /// <param name="token">The fake token.</param>
        /// <returns>The identifier, or null when the text is not a fake token.</returns>
        public int? Unprotect(string token)
        {
            return token is not null && token.StartsWith("token", StringComparison.Ordinal) && int.TryParse(token.AsSpan(5), out int eventId) ? eventId : null;
        }
    }
}
