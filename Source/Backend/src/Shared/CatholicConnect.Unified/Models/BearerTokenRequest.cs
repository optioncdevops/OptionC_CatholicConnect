namespace CatholicConnect.Unified.Models
{
    /// <summary>
    /// How to obtain (and when to refresh) a bearer token from a remote service; see <c>IHttpBearerTokenCache</c>.
    /// </summary>
    public class BearerTokenRequest
    {
        /// <summary>Gets or sets the absolute URL that the credentials are posted to.</summary>
        public string TokenUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sign-in fields posted as JSON (for example "userName" and "password"); when it is empty or a
        /// value is blank no request is made and <see cref="FallbackToken"/> is returned.
        /// </summary>
        public IDictionary<string, string> Credentials { get; set; } = new Dictionary<string, string>();

        /// <summary>Gets or sets the token returned when no sign-in is possible or it fails and <see cref="ThrowOnFailure"/> is false.</summary>
        public string FallbackToken { get; set; } = string.Empty;

        /// <summary>Gets or sets how many minutes before its expiry a cached token is renewed.</summary>
        public int RefreshMarginMinutes { get; set; } = 1;

        /// <summary>Gets or sets the lifetime in hours assumed when the response carries no expiry.</summary>
        public int DefaultLifetimeHours { get; set; } = 4;

        /// <summary>Gets or sets a value indicating whether a failed sign-in throws instead of returning the fallback token.</summary>
        public bool ThrowOnFailure { get; set; }

        /// <summary>Gets or sets a value indicating whether the cached token is ignored and a new one is requested.</summary>
        public bool ForceRefresh { get; set; }
    }
}
