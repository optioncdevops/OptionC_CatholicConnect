namespace CatholicConnect.Gateway
{
    /// <summary>
    /// Swagger UI at the gateway. Downstream specs stay <c>/api/v1/{controller}/{action}</c>; the rewritten
    /// <c>servers</c> entry (see <see cref="GatewayOpenApiRewrite"/>) makes Try-it-out use <c>/{service}/api/v1/...</c>.
    /// The service documents are discovered from each service every time the UI page is opened.
    /// </summary>
    internal static class GatewaySwaggerUi
    {
        /// <summary>
        /// Registers Swagger UI and the middleware that refreshes its document list when the UI page is requested.
        /// </summary>
        /// <param name="app">The web application being configured.</param>
        /// <returns>The configured application builder.</returns>
        internal static IApplicationBuilder UseGatewaySwaggerUi(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);

            string routePrefix = "/" + (app.Configuration[$"{ConfigSection.Gateway}:SwaggerRoutePrefix"] ?? "swagger").Trim('/');
            SwaggerUIOptions? uiOptions = null;

            // Registered before UseSwaggerUI so the list is current when the index page is rendered.
            app.Use(async (context, next) =>
            {
                if (uiOptions is not null && IsIndexRequest(context.Request, routePrefix))
                {
                    var catalog = context.RequestServices.GetRequiredService<GatewayDocsCatalog>();
                    uiOptions.ConfigObject.Urls = await BuildUrlsAsync(catalog, context.RequestAborted);
                }

                await next(context);
            });

            return app.UseSwaggerUI(options =>
            {
                uiOptions = options;
                options.ConfigObject.Urls = [];
                options.DocumentTitle = GatewayDocs.Title;
                options.DocExpansion(DocExpansion.None);
                options.DefaultModelExpandDepth(-1);
                options.DisplayRequestDuration();
                options.RoutePrefix = routePrefix.TrimStart('/');
                options.EnableDeepLinking();
            });
        }

        private static async Task<List<UrlDescriptor>> BuildUrlsAsync(GatewayDocsCatalog catalog, CancellationToken cancellationToken)
        {
            var urls = new List<UrlDescriptor>();
            foreach (var doc in await catalog.GetDocsAsync(cancellationToken))
            {
                urls.Add(new UrlDescriptor { Url = GatewayDocs.SpecUrl(doc), Name = GatewayDocs.DisplayName(doc) });
            }

            return urls;
        }

        private static bool IsIndexRequest(HttpRequest request, string routePrefix)
        {
            if (!HttpMethods.IsGet(request.Method))
            {
                return false;
            }

            // The document list is embedded in index.js (Swagger UI 5); index.html is the entry page.
            var path = request.Path;
            return path.Equals($"{routePrefix}/index.js", StringComparison.OrdinalIgnoreCase)
                || path.Equals($"{routePrefix}/index.html", StringComparison.OrdinalIgnoreCase);
        }
    }
}
