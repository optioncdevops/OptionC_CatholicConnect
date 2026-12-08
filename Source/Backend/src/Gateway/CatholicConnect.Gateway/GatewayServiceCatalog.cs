namespace CatholicConnect.Gateway
{
    /// <summary>
    /// One downstream microservice registered on CatholicConnect.Gateway.
    /// </summary>
    /// <param name="Name">Lowercase service key from configuration (for example "audit-report").</param>
    /// <param name="Label">Display label used in the Swagger UI and Scalar document lists.</param>
    /// <param name="PathPrefix">Public gateway path prefix (for example "/audit-report").</param>
    /// <param name="UpstreamOrigin">Origin of the service API host (for example "http://localhost:5109").</param>
    /// <param name="DangerousAcceptAnyServerCertificate">True to skip TLS certificate validation towards the service; false by default.</param>
    /// <param name="UploadRoutes">Upload paths of the service whose body limit is above (or below) the gateway default (<c>UploadRoutes</c>); empty when none.</param>
    internal sealed record GatewayServiceDefinition(string Name, string Label, string PathPrefix, string UpstreamOrigin, bool DangerousAcceptAnyServerCertificate, IReadOnlyList<GatewayUploadRoute> UploadRoutes);

    /// <summary>
    /// Binds <c>Gateway:Services</c> from appsettings. Add a new microservice by adding a JSON entry:
    /// the YARP routes are generated from this list, and the Swagger and Scalar documents are discovered from each
    /// service at runtime (see <see cref="GatewayDocsCatalog"/>), so no gateway code changes.
    /// </summary>
    internal static class GatewayServiceCatalog
    {
        /// <summary>
        /// The longest a call may stay idle on the way to a service before the gateway answers 504, in seconds. YARP's default is 100; the
        /// Diocese school reports build a whole Excel file in the legacy system and need more. It equals the frontend report timeout (300 s);
        /// a service that forwards to another system sets its own, shorter limit so its own message is the one the user sees.
        /// </summary>
        private const int UpstreamActivityTimeoutSeconds = 300;

        /// <summary>
        /// Loads the enabled gateway services from <c>Gateway:Services</c>.
        /// </summary>
        /// <param name="configuration">Application configuration.</param>
        /// <returns>The enabled services, sorted by service key (the configuration provider returns child keys sorted).</returns>
        internal static IReadOnlyList<GatewayServiceDefinition> Load(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            var services = new List<GatewayServiceDefinition>();
            foreach (var child in configuration.GetSection($"{ConfigSection.Gateway}:Services").GetChildren())
            {
                var service = BindService(child);
                if (service is not null)
                {
                    services.Add(service);
                }
            }

            return services;
        }

        /// <summary>
        /// Builds YARP routes and clusters so each service is reached only as <c>/{prefix}/{**catch-all}</c>
        /// (for example <c>/parish/api/v1/Parish/GetParishes</c>). The prefix is stripped before forwarding.
        /// Each upload path of a service gets one more route on the same cluster, matched on the exact path <c>{prefix}{path}</c>
        /// with <see cref="GatewayUploadLimits.RouteOrder"/> (chosen before the catch-all) and its body limit in the route metadata
        /// (<see cref="GatewayUploadLimits.MaxRequestBodySizeKey"/>), read by <see cref="GatewayUploadLimits.ApplyAsync"/>.
        /// </summary>
        /// <param name="services">The enabled gateway services.</param>
        /// <returns>The routes and clusters to load into YARP.</returns>
        internal static (IReadOnlyList<RouteConfig> Routes, IReadOnlyList<ClusterConfig> Clusters) BuildProxy(IReadOnlyList<GatewayServiceDefinition> services)
        {
            ArgumentNullException.ThrowIfNull(services);

            if (services.Count == 0)
            {
                throw new InvalidOperationException(GatewayMessages.NoEnabledServices);
            }

            var routes = new List<RouteConfig>(services.Count);
            var clusters = new List<ClusterConfig>(services.Count);

            foreach (var service in services)
            {
                string clusterId = $"{service.Name}-cluster";

                var transforms = new List<IReadOnlyDictionary<string, string>>
                {
                    new Dictionary<string, string> { ["PathRemovePrefix"] = service.PathPrefix }
                };

                routes.Add(new RouteConfig
                {
                    RouteId = $"{service.Name}-route",
                    ClusterId = clusterId,
                    Match = new RouteMatch { Path = $"{service.PathPrefix}/{{**catch-all}}" },
                    Transforms = transforms
                });

                for (int index = 0; index < service.UploadRoutes.Count; index++)
                {
                    var upload = service.UploadRoutes[index];
                    routes.Add(new RouteConfig
                    {
                        RouteId = $"{service.Name}-upload-route-{index + 1}",
                        ClusterId = clusterId,
                        Order = GatewayUploadLimits.RouteOrder,
                        Match = new RouteMatch { Path = $"{service.PathPrefix}{upload.Path}" },
                        Transforms = transforms,
                        Metadata = new Dictionary<string, string> { [GatewayUploadLimits.MaxRequestBodySizeKey] = upload.MaxRequestBodySize.ToString(CultureInfo.InvariantCulture) }
                    });
                }

                clusters.Add(new ClusterConfig
                {
                    ClusterId = clusterId,
                    Destinations = new Dictionary<string, DestinationConfig>(StringComparer.OrdinalIgnoreCase)
                    {
                        [$"{service.Name}-api"] = new DestinationConfig { Address = service.UpstreamOrigin }
                    },
                    HttpClient = new HttpClientConfig
                    {
                        DangerousAcceptAnyServerCertificate = service.DangerousAcceptAnyServerCertificate
                    },
                    HttpRequest = new ForwarderRequestConfig { ActivityTimeout = TimeSpan.FromSeconds(UpstreamActivityTimeoutSeconds) }
                });
            }

            return (routes, clusters);
        }

        private static GatewayServiceDefinition? BindService(IConfigurationSection section)
        {
            if (section.GetValue<bool?>("Enabled") == false)
            {
                return null;
            }

            string name = section.Key.Trim().ToLowerInvariant();
            if (name.Length == 0)
            {
                return null;
            }

            string origin = (section["UpstreamOrigin"] ?? string.Empty).Trim().TrimEnd('/');
            if (origin.Length == 0)
            {
                throw new InvalidOperationException(GatewayMessages.ServiceMissingUpstreamOrigin.Replace("{0}", name, StringComparison.Ordinal));
            }

            string? label = section["Label"];
            return new GatewayServiceDefinition(
                name,
                string.IsNullOrWhiteSpace(label) ? name : label.Trim(),
                GatewayDocs.NormalizePrefix(section["PathPrefix"], name),
                origin,
                section.GetValue<bool?>("DangerousAcceptAnyServerCertificate") ?? false,
                GatewayUploadLimits.BindRoutes(section.GetSection(GatewayUploadLimits.UploadRoutesKey), name));
        }
    }
}
