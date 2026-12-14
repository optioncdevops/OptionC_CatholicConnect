namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// AIAssistant-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class AIAssistantErrorCodes
    {
        /// <summary>The model provider could not answer (a refused key, a busy or unreachable provider, no adapter): HTTP 503.</summary>
        public const int ServiceUnavailable = 503;
    }

    /// <summary>
    /// AIAssistant-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// </summary>
    public static class AIAssistantMessages
    {
        /// <summary>The token carries no Acutis audience, so the staff pages refuse it.</summary>
        public const string StaffOnly = "This page is only available to Acutis staff.";

        /// <summary>The host is started without the portal audience or without an Acutis audience in the accepted audiences.</summary>
        public const string AudienceSettingMissing = "JWTSetting:Audience and an Acutis audience in JWTSetting:AdditionalAudiences are required by the AI assistant service.";
    }

    /// <summary>
    /// Log templates written by the AIAssistant service.
    /// </summary>
    public static class AIAssistantLogMessages
    {
        /// <summary>A staff action was refused; the arguments are the user, the feature and whether the action writes.</summary>
        public const string AccessDenied = "AI Integration access denied for user {UserId} on feature {FeatureId} (write: {RequiresWrite}).";

        /// <summary>A staff action was refused because the token is not an Acutis token; the argument is the user.</summary>
        public const string NotStaffToken = "AI Integration staff page refused for user {UserId}: the token is not an Acutis token.";

        /// <summary>The right check failed; the arguments are the user and the feature.</summary>
        public const string AccessCheckFailed = "AI Integration right check failed for user {UserId} on feature {FeatureId}.";

        /// <summary>Reading the assistant status of a portal user failed; the argument is the user.</summary>
        public const string StatusFailed = "Reading the AI assistant status failed for user {UserId}.";
    }
}
