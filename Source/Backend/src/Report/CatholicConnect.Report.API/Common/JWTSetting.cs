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
        /// Gets or sets the further audiences the Report API accepts besides Audience (never written into a token). CatholicConnect.Clients, the audience of
        /// the tokens the Parish API issues, is listed here for the sacrament certificates opened from the Parish app (Audience, the Acutis audience, is still configured but no longer
        /// needed: it served the Diocese List and the Report Portal, both removed on 2026-11-30). Each certificate still checks the token's parish and right.
        /// </summary>
        public string[] AdditionalAudiences { get; set; } = [];

        /// <summary>
        /// Gets every audience a token may carry to be accepted: Audience followed by AdditionalAudiences, blanks left out, each once. Empty means the
        /// audience is not validated.
        /// </summary>
        public IReadOnlyList<string> AcceptedAudiences => [.. new[] { Audience }.Concat(AdditionalAudiences).Where(audience => !string.IsNullOrWhiteSpace(audience)).Select(audience => audience!.Trim()).Distinct(StringComparer.Ordinal)];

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
