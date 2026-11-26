namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// Where Donor's server reads the organisation logos uploaded in the Acutis portal (the "AcutisLogo" configuration section; owner decision 2026-11-26: the logo is
    /// uploaded in CHMS and kept in the ParishAcutis file folder, Donor shows it on its Subscribe page). The ParishAcutis action is anonymous, so no credential is set.
    /// An empty or invalid base URL turns the read off: Donor then shows its own logo file as before.
    /// </summary>
    public class AcutisLogoSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "AcutisLogo";

        /// <summary>Name of the HttpClient registered for the reads.</summary>
        public const string HttpClientName = "AcutisLogo";

        /// <summary>The path of the ParishAcutis logo action below the base URL, followed by the organisation id.</summary>
        public const string ImagePath = "/api/v1/OrganizationLogo/GetOrganizationLogoImage?organizationId=";

        /// <summary>How long one read may take before Donor falls back to its own logo, in seconds.</summary>
        public const int TimeoutSeconds = 5;

        /// <summary>The largest answer read, in bytes (2 MB: the Acutis portal accepts logos of at most 1 MB).</summary>
        public const long MaxResponseBytes = 2_097_152;

        /// <summary>
        /// Gets or sets the base URL of the ParishAcutis API (AcutisLogo:BaseUrl), without a trailing slash, for example https://localhost:5081. The value differs
        /// per environment; it is trimmed and a trailing slash is removed.
        /// </summary>
        public string BaseUrl { get; set => field = value?.Trim().TrimEnd('/') ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the base URL is an absolute http or https address (a deployment placeholder is not).
        /// </summary>
        public bool IsConfigured => Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }
}
