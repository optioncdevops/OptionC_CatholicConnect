namespace CatholicConnect.Gateway
{
    /// <summary>
    /// One upload path of a downstream service whose request body may be larger than the gateway's default limit.
    /// </summary>
    /// <param name="Path">Path of the action below the service prefix, with a leading slash (for example "/api/v1/Application/Apply").</param>
    /// <param name="MaxRequestBodySize">Largest request body allowed on this path, in bytes.</param>
    internal sealed record GatewayUploadRoute(string Path, long MaxRequestBodySize);

    /// <summary>
    /// Request body limits of the gateway. Every request is capped at <see cref="DefaultMaxRequestBodySize"/>; a service may list
    /// upload paths under <c>Gateway:Services:{name}:UploadRoutes</c> (<c>[{ "Path": "/api/v1/...", "MaxRequestBodySize": 52428800 }]</c>),
    /// and each of them gets its own YARP route that carries its limit in the route metadata, applied by <see cref="ApplyAsync"/>
    /// before the request body is read.
    /// </summary>
    internal static class GatewayUploadLimits
    {
        /// <summary>The request body limit of every request that is not on a configured upload path: 10 MB.</summary>
        internal const long DefaultMaxRequestBodySize = 10 * 1024 * 1024;

        /// <summary>Name of the configuration list of upload paths inside a <c>Gateway:Services:{name}</c> entry.</summary>
        internal const string UploadRoutesKey = "UploadRoutes";

        /// <summary>Name of the path value of one upload route entry.</summary>
        internal const string PathKey = "Path";

        /// <summary>Name of the body limit value of one upload route entry; also the route metadata key that carries the limit.</summary>
        internal const string MaxRequestBodySizeKey = "MaxRequestBodySize";

        /// <summary>Route order of an upload route: lower than the service's catch-all route (no order, 0), so the exact path is chosen first.</summary>
        internal const int RouteOrder = -1;

        /// <summary>
        /// Binds the upload paths of one service from its <c>UploadRoutes</c> list.
        /// </summary>
        /// <param name="section">The <c>UploadRoutes</c> section of the service entry; an absent section gives an empty list.</param>
        /// <param name="serviceName">The service key, named in the exception text.</param>
        /// <returns>The upload paths, each with a leading slash and no trailing slash.</returns>
        /// <exception cref="InvalidOperationException">An entry has no path, or a limit that is missing or not above zero.</exception>
        internal static IReadOnlyList<GatewayUploadRoute> BindRoutes(IConfigurationSection section, string serviceName)
        {
            ArgumentNullException.ThrowIfNull(section);

            var routes = new List<GatewayUploadRoute>();
            foreach (var child in section.GetChildren())
            {
                string path = (child[PathKey] ?? string.Empty).Trim().TrimEnd('/');
                long? limit = child.GetValue<long?>(MaxRequestBodySizeKey);
                if (path.Length == 0 || limit is null or <= 0)
                {
                    throw new InvalidOperationException(GatewayMessages.UploadRouteInvalid.Replace("{0}", serviceName, StringComparison.Ordinal));
                }

                routes.Add(new GatewayUploadRoute(path.StartsWith('/') ? path : $"/{path}", limit.Value));
            }

            return routes;
        }

        /// <summary>
        /// Proxy pipeline step: when the matched route carries a <see cref="MaxRequestBodySizeKey"/> metadata value, raises (or lowers)
        /// the request body limit of this request to it, provided the body has not started to be read; then runs the next step.
        /// Any other route keeps the server's default limit.
        /// </summary>
        /// <param name="context">The proxied request.</param>
        /// <param name="next">The next step of the proxy pipeline.</param>
        /// <returns>The task of the next step.</returns>
        internal static Task ApplyAsync(HttpContext context, RequestDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);

            var metadata = context.GetReverseProxyFeature().Route.Config.Metadata;
            var bodySize = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (metadata is not null && metadata.TryGetValue(MaxRequestBodySizeKey, out string? value) && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long limit) && bodySize is { IsReadOnly: false })
            {
                bodySize.MaxRequestBodySize = limit;
            }

            return next(context);
        }
    }
}
