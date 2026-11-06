namespace CatholicConnect.Gateway
{
    /// <summary>
    /// Shared gateway-docs helpers used by the Swagger UI and Scalar pages. The documents themselves are discovered
    /// at runtime by <see cref="GatewayDocsCatalog"/>.
    /// </summary>
    internal static class GatewayDocs
    {
        /// <summary>
        /// Title shown by the Swagger UI and Scalar pages.
        /// </summary>
        internal const string Title = "Catholic Connect API Gateway";

        /// <summary>
        /// Turns a configured path prefix into the "/prefix" form (leading slash, no trailing slash).
        /// </summary>
        /// <param name="value">Configured prefix; may be null or blank.</param>
        /// <param name="name">Service key used when no prefix is configured.</param>
        /// <returns>The normalized prefix.</returns>
        internal static string NormalizePrefix(string? value, string name)
        {
            string prefix = string.IsNullOrWhiteSpace(value) ? $"/{name}" : value.Trim();
            return (prefix.StartsWith('/') ? prefix : $"/{prefix}").TrimEnd('/');
        }

        /// <summary>
        /// Builds the gateway URL of a service's swagger.json.
        /// </summary>
        /// <param name="doc">The discovered document.</param>
        /// <returns>The URL, for example "/parish/swagger/Parish/swagger.json".</returns>
        internal static string SpecUrl(GatewayDiscoveredDoc doc)
        {
            return $"{doc.PathPrefix}/swagger/{doc.Name}/swagger.json";
        }

        /// <summary>
        /// Builds the label shown in the document pickers, for example "External API.ExternalAPI".
        /// </summary>
        /// <param name="doc">The discovered document.</param>
        /// <returns>The display name.</returns>
        internal static string DisplayName(GatewayDiscoveredDoc doc)
        {
            return $"{doc.Label}.{doc.Name}";
        }
    }
}
