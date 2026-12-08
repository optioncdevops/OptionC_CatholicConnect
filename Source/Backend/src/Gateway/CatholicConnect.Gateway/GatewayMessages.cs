namespace CatholicConnect.Gateway
{
    /// <summary>
    /// Text of the exceptions thrown while the gateway reads its Gateway:Services configuration at start-up.
    /// A template holds numbered placeholders ({0}) that the thrower fills in; the text is never sent to a client.
    /// </summary>
    internal static class GatewayMessages
    {
        /// <summary>No Gateway:Services entry is enabled, so there is nothing to route to.</summary>
        public const string NoEnabledServices = "CatholicConnect.Gateway has no enabled downstream services. Add Gateway:Services entries with PathPrefix and UpstreamOrigin.";

        /// <summary>A Gateway:Services entry has no UpstreamOrigin; {0} is the service key.</summary>
        public const string ServiceMissingUpstreamOrigin = "Gateway service '{0}' is missing UpstreamOrigin.";

        /// <summary>An UploadRoutes entry of a Gateway:Services entry has no Path or no MaxRequestBodySize above zero; {0} is the service key.</summary>
        public const string UploadRouteInvalid = "Gateway service '{0}' has an UploadRoutes entry without a Path or without a MaxRequestBodySize above zero.";
    }
}
