namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Typed binding of the "LegacyDioceseApi" configuration section: where the legacy OptionC Diocese API is and how the Diocese service
    /// signs its tokens (owner decisions O1 and O9 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md). The link of each diocese to
    /// the legacy system is not a setting: it is kept on dbo.Diocese (LegacyDioceseId, LegacyUserId) and edited on the Acutis Diocese form
    /// (owner decision O15).
    /// </summary>
    public class LegacyDioceseApiSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "LegacyDioceseApi";

        /// <summary>Shortest life of a legacy token, in minutes.</summary>
        public const int MinTokenMinutes = 1;

        /// <summary>Longest life of a legacy token, in minutes: a token signed for one call never needs more.</summary>
        public const int MaxTokenMinutes = 60;

        /// <summary>
        /// Gets or sets the address of the legacy API without a trailing slash (for example the legacy launch profile on port 5012). Trimmed;
        /// an empty value means the legacy API is not configured and every forwarded call answers 500 with a logged reason.
        /// </summary>
        public string BaseUrl { get; set => field = value?.Trim().TrimEnd('/') ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets or sets how long one forwarded call may take, in seconds, before it is abandoned (a report export can be slow).
        /// </summary>
        public int TimeoutSeconds { get; set; } = 100;

        /// <summary>
        /// Gets or sets how long a legacy token signed by the Diocese service is valid, in minutes. A token is signed for every call and
        /// never leaves the server, so a short life is enough. A configured value is held between MinTokenMinutes and MaxTokenMinutes.
        /// </summary>
        public int TokenMinutes { get; set => field = Math.Clamp(value, MinTokenMinutes, MaxTokenMinutes); } = 10;

        /// <summary>
        /// Gets or sets the key the legacy API validates its tokens with (its JWTSetting:SecurityKey). A secret: kept only in user-secrets
        /// or the environment variable LegacyDioceseApi__SigningKey, never in a committed file. Trimmed; empty means not configured.
        /// </summary>
        public string SigningKey { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    }
}
