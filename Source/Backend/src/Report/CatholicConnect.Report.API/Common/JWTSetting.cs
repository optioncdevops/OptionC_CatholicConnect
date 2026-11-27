namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Strongly typed settings bound from the "JWTSetting" configuration section.
    /// The same section (issuer, audience and signing key) is used by every service so that a token issued by the
    /// Auth service is accepted by all the others.
    /// </summary>
    public class JWTSetting
    {
        /// <summary>
        /// Gets or sets the secret key used to sign and validate JWT access tokens (at least 32 ASCII characters).
        /// </summary>
        public string? SecurityKey { get; set; }

        /// <summary>
        /// Gets or sets the audience written into and validated on tokens; validation is skipped when empty.
        /// </summary>
        public string? Audience { get; set; }

        /// <summary>
        /// Gets or sets the issuer written into and validated on tokens; validation is skipped when empty.
        /// </summary>
        public string? Issuer { get; set; }

        /// <summary>
        /// Gets or sets how many minutes an issued access token is valid; 1440 (one day, the lifetime of the legacy portal token) when not configured.
        /// </summary>
        public int AccessTokenMinutes { get; set; } = 1440;
    }
}
