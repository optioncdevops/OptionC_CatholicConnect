namespace CatholicConnect.Gateway
{
    /// <summary>
    /// Start page of the gateway: the choice between the Swagger UI and Scalar, and the list of service path prefixes.
    /// The page itself is the shared <see cref="ApiStartPage"/>, so the gateway and every service look the same.
    /// </summary>
    internal static class GatewayStartPage
    {
        /// <summary>
        /// Builds the start page HTML from the configured services.
        /// </summary>
        /// <param name="configuration">Application configuration.</param>
        /// <param name="docsEnabled">False when the Swagger UI and Scalar are not served (outside Development and Staging, security review L4): the page then has no documentation links.</param>
        /// <returns>The HTML document.</returns>
        internal static string Html(IConfiguration configuration, bool docsEnabled = true)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            List<ApiStartPageItem> items = [.. GatewayServiceCatalog.Load(configuration)
                .Select(service => new ApiStartPageItem(service.Label, $"{service.PathPrefix}/api/v1/{{controller}}/{{action}}"))];
            string swaggerPrefix = (configuration[$"{ConfigSection.Gateway}:SwaggerRoutePrefix"] ?? "swagger").Trim('/');

            List<ApiStartPageLink> links = docsEnabled
                ? [new ApiStartPageLink(ApiStartPage.SwaggerName, ApiStartPage.SwaggerDescription, $"/{swaggerPrefix}"), new ApiStartPageLink(ApiStartPage.ScalarName, ApiStartPage.ScalarDescription, "/scalar")]
                : [];

            return ApiStartPage.Html(new ApiStartPageModel(
                GatewayDocs.Title,
                "One entry point for every microservice. Pick how you want to explore the API.",
                links,
                "Service paths",
                "Every microservice is reached through its gateway prefix. Add a new service under Gateway:Services.",
                items,
                string.Empty));
        }
    }
}
