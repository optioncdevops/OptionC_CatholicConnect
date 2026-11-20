namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Limits of the calls forwarded to the legacy OptionC Diocese API.
    /// </summary>
    public static class LegacyDioceseLimits
    {
        /// <summary>Longest legacy controller or action name accepted in a forwarded route (the longest allowed one has 45 characters).</summary>
        public const int NameMaxLength = 60;

        /// <summary>Longest wait for a connection to the legacy API, in seconds, before a forwarded call ends in 503 (the whole call is LegacyDioceseApi:TimeoutSeconds).</summary>
        public const int ConnectTimeoutSeconds = 15;
    }
}
