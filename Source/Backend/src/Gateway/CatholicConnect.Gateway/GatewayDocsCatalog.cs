namespace CatholicConnect.Gateway
{
    /// <summary>
    /// One Swagger document discovered on a downstream service.
    /// </summary>
    /// <param name="PathPrefix">Gateway path prefix of the service.</param>
    /// <param name="Label">Display label of the service.</param>
    /// <param name="Name">Name of the Swagger document.</param>
    internal readonly record struct GatewayDiscoveredDoc(string PathPrefix, string Label, string Name);

    /// <summary>
    /// Discovers each downstream service's Swagger document names at runtime from
    /// <c>{UpstreamOrigin}/swagger/docs.json</c>, so a new document or service needs no gateway configuration.
    /// Results are cached briefly; a service that is down keeps its last known documents and is retried soon.
    /// </summary>
    internal sealed partial class GatewayDocsCatalog(IConfiguration configuration, ILogger<GatewayDocsCatalog> logger): IDisposable
    {
        private static readonly TimeSpan _foundTtl = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _missingTtl = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(3);

        private readonly Dictionary<string, HttpClient> _clients = [];
        private readonly Dictionary<string, CacheEntry> _cache = [];
        private readonly Lock _gate = new();

        private sealed record CacheEntry(string[] Docs, DateTime ExpiresUtc);

        /// <summary>
        /// Gets the documents of every enabled service, in the order of the sorted service keys.
        /// </summary>
        /// <param name="cancellationToken">Cancels the discovery.</param>
        /// <returns>The discovered documents.</returns>
        public async Task<IReadOnlyList<GatewayDiscoveredDoc>> GetDocsAsync(CancellationToken cancellationToken)
        {
            var services = GatewayServiceCatalog.Load(configuration);
            string[][] perService = await Task.WhenAll(services.Select(service => GetServiceDocsAsync(service, cancellationToken)));

            var docs = new List<GatewayDiscoveredDoc>();
            for (int index = 0; index < services.Count; index++)
            {
                docs.AddRange(perService[index].Select(name => new GatewayDiscoveredDoc(services[index].PathPrefix, services[index].Label, name)));
            }

            return docs;
        }

        /// <summary>
        /// Disposes the HTTP client held for each downstream service.
        /// </summary>
        public void Dispose()
        {
            foreach (var client in _clients.Values)
            {
                client.Dispose();
            }
        }

        [LoggerMessage(Level = LogLevel.Warning, Message = "Swagger documents of '{Service}' could not be read from {Origin}: {Reason}")]
        private partial void LogDocsUnavailable(string service, string origin, string reason);

        private async Task<string[]> GetServiceDocsAsync(GatewayServiceDefinition service, CancellationToken cancellationToken)
        {
            CacheEntry? cached;
            lock (_gate)
            {
                _cache.TryGetValue(service.Name, out cached);
            }

            if (cached is not null && cached.ExpiresUtc > DateTime.UtcNow)
            {
                return cached.Docs;
            }

            string[] docs;
            TimeSpan ttl;
            try
            {
                docs = await FetchAsync(service, cancellationToken);
                ttl = _foundTtl;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested
                && exception is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
            {
                LogDocsUnavailable(service.Name, service.UpstreamOrigin, exception.Message);
                docs = cached?.Docs ?? [];
                ttl = _missingTtl;
            }

            lock (_gate)
            {
                _cache[service.Name] = new CacheEntry(docs, DateTime.UtcNow + ttl);
            }

            return docs;
        }

        private async Task<string[]> FetchAsync(GatewayServiceDefinition service, CancellationToken cancellationToken)
        {
            var client = GetClient(service);
            using var response = await client.GetAsync($"{service.UpstreamOrigin}{SwaggerModuleDoc.DocListPath}", cancellationToken);
            response.EnsureSuccessStatusCode();

            string[]? names = await response.Content.ReadFromJsonAsync<string[]>(cancellationToken);
            return [.. (names ?? []).Where(name => !string.IsNullOrWhiteSpace(name))];
        }

        // Used when DangerousAcceptAnyServerCertificate is set: accepts a valid certificate or a localhost/127.0.0.1
        // development certificate and rejects everything else.
        private static bool ValidateLocalCertificate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors sslPolicyErrors)
        {
            _ = sender;
            _ = chain;

            if (sslPolicyErrors == SslPolicyErrors.None)
            {
                return true;
            }

            return certificate is X509Certificate2 cert
                && (cert.Subject.Contains("localhost", StringComparison.OrdinalIgnoreCase)
                    || cert.Subject.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase));
        }

        private HttpClient GetClient(GatewayServiceDefinition service)
        {
            lock (_gate)
            {
                if (!_clients.TryGetValue(service.Name, out var client))
                {
                    var handler = new SocketsHttpHandler();
                    if (service.DangerousAcceptAnyServerCertificate)
                    {
                        handler.SslOptions = new SslClientAuthenticationOptions
                        {
                            RemoteCertificateValidationCallback = ValidateLocalCertificate
                        };
                    }

                    client = new HttpClient(handler) { Timeout = _requestTimeout };
                    _clients[service.Name] = client;
                }

                return client;
            }
        }
    }
}
