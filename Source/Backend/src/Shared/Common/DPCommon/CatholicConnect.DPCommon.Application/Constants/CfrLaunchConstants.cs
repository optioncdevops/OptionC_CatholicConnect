namespace CatholicConnect.DPCommon.Application.Constants
{
    /// <summary>
    /// The kind of entity a CFR launch is for (the numbers are core.OrgEntityType in CFR).
    /// </summary>
    public enum CfrLaunchEntityType
    {
        /// <summary>No entity was named, or the text is not one of the three kinds.</summary>
        None = 0,

        /// <summary>An organization (1); the Diocese and Parish apps do not accept it.</summary>
        Organization = 1,

        /// <summary>A diocese (2).</summary>
        Diocese = 2,

        /// <summary>A parish or a mission parish (3).</summary>
        Parish = 3
    }

    /// <summary>
    /// Names, paths and the converter of the CFR app hub launch shared by the Diocese and Parish services.
    /// </summary>
    public static class CfrLaunchConstants
    {
        /// <summary>The name of the HttpClient of the CFR launch call.</summary>
        public const string HttpClientName = "CfrLaunch";

        /// <summary>CFR.Sync sign-in path.</summary>
        public const string LoginPath = "/api/v1/Auth/Login";

        /// <summary>CFR path that exchanges the one-time code of an app hub launch.</summary>
        public const string ExchangeTokenPath = "/api/v1/CFRLaunch/ExchangeToken";

        /// <summary>CFR path that tells whether a parish holds Arc Alerts (query productParishId).</summary>
        public const string ArcAlertsAccessPath = "/api/v1/ArcAlerts/GetAccess";

        /// <summary>CFR path that turns a person's Arc Alerts text and email alerts on or off.</summary>
        public const string ArcAlertsSavePreferencesPath = "/api/v1/ArcAlerts/SaveAlertPreferences";

        /// <summary>The CFR DataSync path that changes a person's mobile number and / or sign-in e-mail in Arc Alerts (PUT).</summary>
        public const string ArcAlertsSaveContactPath = "/api/v1/ArcAlerts/SaveContact";

        /// <summary>The launch page of the Diocese and Parish apps (CFR sends a person here with a code).</summary>
        public const string LaunchPagePath = "/sso/authorization";

        /// <summary>The query parameter of the launch page that carries the one-time code.</summary>
        public const string CodeQueryName = "code";

        /// <summary>The query parameter of the launch page that carries the entity kind the person chose in the hub.</summary>
        public const string EntityTypeQueryName = "entityType";

        /// <summary>The text of a diocese.</summary>
        public const string DioceseText = "diocese";

        /// <summary>The text of a parish.</summary>
        public const string ParishText = "parish";

        /// <summary>The text of an organization.</summary>
        public const string OrganizationText = "organization";

        /// <summary>The seconds the call to CFR may take.</summary>
        public const int TimeoutSeconds = 30;

        /// <summary>
        /// Reads the entity kind from the text the browser or CFR sent: "diocese" or "2", "parish" or "3", "organization" or "1" (case and spaces ignored).
        /// </summary>
        /// <param name="text">The text; null, blank and anything else answer None.</param>
        /// <returns>The kind, or None.</returns>
        public static CfrLaunchEntityType ToEntityType(string? text)
        {
            return text?.Trim().ToLowerInvariant() switch
            {
                DioceseText or "2" => CfrLaunchEntityType.Diocese,
                ParishText or "3" => CfrLaunchEntityType.Parish,
                OrganizationText or "1" => CfrLaunchEntityType.Organization,
                _ => CfrLaunchEntityType.None
            };
        }
    }
}
