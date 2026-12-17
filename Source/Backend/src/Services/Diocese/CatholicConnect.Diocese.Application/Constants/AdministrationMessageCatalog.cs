namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// User-facing messages of the Administration pages of the Diocese portal (General Settings, User Rights) returned in ResultArgs.StatusMessage or by a validator,
    /// in addition to DioceseMessages. Title Case, a complete sentence ending with a period, like the rest of the Diocese catalog (backend-api-standards rule 0.27).
    /// </summary>
    public static class AdministrationMessages
    {
        /// <summary>The Deanery id prefix (VicariatePrefix) is missing while ids are generated automatically.</summary>
        public const string VicariatePrefixRequired = "Deanery Id Prefix Is Required.";

        /// <summary>The Parish id prefix is missing while ids are generated automatically.</summary>
        public const string ParishPrefixRequired = "Parish Id Prefix Is Required.";

        /// <summary>The Cluster id prefix (MissionParishPrefix) is missing while ids are generated automatically.</summary>
        public const string MissionParishPrefixRequired = "Cluster Id Prefix Is Required.";

        /// <summary>The Staff id prefix is missing while ids are generated automatically.</summary>
        public const string StaffPrefixRequired = "Staff Id Prefix Is Required.";

        /// <summary>The Deanery id prefix holds a character other than a letter, a digit or a hyphen.</summary>
        public const string VicariatePrefixInvalid = "Deanery Id Prefix May Contain Only Letters, Digits And Hyphens.";

        /// <summary>The Parish id prefix holds a character other than a letter, a digit or a hyphen.</summary>
        public const string ParishPrefixInvalid = "Parish Id Prefix May Contain Only Letters, Digits And Hyphens.";

        /// <summary>The Cluster id prefix holds a character other than a letter, a digit or a hyphen.</summary>
        public const string MissionParishPrefixInvalid = "Cluster Id Prefix May Contain Only Letters, Digits And Hyphens.";

        /// <summary>The Staff id prefix holds a character other than a letter, a digit or a hyphen.</summary>
        public const string StaffPrefixInvalid = "Staff Id Prefix May Contain Only Letters, Digits And Hyphens.";

        /// <summary>The Google Calendar id holds a space (an id is an e-mail-like address or one word).</summary>
        public const string GoogleCalendarIdInvalid = "Google Calendar Id Must Not Contain Spaces.";

        /// <summary>The Google Calendar url is not an absolute https address.</summary>
        public const string GoogleCalendarUrlInvalid = "Google Calendar Url Must Be A Valid Https Url.";
    }

    /// <summary>
    /// Log message templates of the Administration pages of the Diocese portal (named placeholders, CA2254), in addition to DioceseLogMessages.
    /// </summary>
    public static class AdministrationLogMessages
    {
        /// <summary>Removing the diocese logo failed.</summary>
        public const string DeleteLogoFailed = "Error while removing the logo of diocese {DioceseId} by user {UserId}";

        /// <summary>Removing the digital signature failed.</summary>
        public const string DeleteSignatureFailed = "Error while removing the digital signature of diocese {DioceseId} by user {UserId}";
    }
}
