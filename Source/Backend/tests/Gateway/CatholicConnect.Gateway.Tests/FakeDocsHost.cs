namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// A local Kestrel host on a random port that stands in for a downstream service: it answers
    /// <c>GET /swagger/docs.json</c> with a configurable status, body and delay and counts the requests it receives.
    /// </summary>
    public sealed class FakeDocsHost: IAsyncDisposable
    {
        private readonly WebApplication _app;
        private int _requestCount;

        private FakeDocsHost(WebApplication app, string origin)
        {
            _app = app;
            Origin = origin;
        }

        /// <summary>Gets the origin (scheme, host and port) the host listens on.</summary>
        public string Origin { get; }

        /// <summary>Gets the number of requests the host has answered.</summary>
        public int RequestCount => Volatile.Read(ref _requestCount);

        /// <summary>Gets or sets the HTTP status the host answers with.</summary>
        public int StatusCode { get; set; } = 200;

        /// <summary>Gets or sets the response body.</summary>
        public string Body { get; set; } = "[]";

        /// <summary>Gets or sets how long the host waits before it answers.</summary>
        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        /// <summary>
        /// Starts a host that answers the document list with the given names.
        /// </summary>
        /// <param name="docNames">Swagger document names the host reports.</param>
        /// <returns>The running host.</returns>
        public static async Task<FakeDocsHost> StartAsync(params string[] docNames)
        {
            ArgumentNullException.ThrowIfNull(docNames);

            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var app = builder.Build();

            FakeDocsHost? host = null;
            app.MapGet("/swagger/docs.json", async (HttpContext context) =>
            {
                Interlocked.Increment(ref host!._requestCount);
                if (host.Delay > TimeSpan.Zero)
                {
                    await Task.Delay(host.Delay, context.RequestAborted);
                }

                return Results.Content(host.Body, "application/json", Encoding.UTF8, host.StatusCode);
            });

            await app.StartAsync();
            host = new FakeDocsHost(app, app.Urls.First().TrimEnd('/'))
            {
                Body = JsonSerializer.Serialize(docNames)
            };

            return host;
        }

        /// <summary>
        /// Stops the host and releases its port.
        /// </summary>
        /// <returns>A task that completes when the host has stopped.</returns>
        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
