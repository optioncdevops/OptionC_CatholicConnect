namespace CatholicConnect.Donor.Application.Tests.Services.Subscription
{
    /// <summary>
    /// Hand-written fake of IAcutisLogoClient: answers with the configured image, or throws the configured exception, and counts the calls.
    /// </summary>
    public sealed class FakeAcutisLogoClient: IAcutisLogoClient
    {
        /// <summary>Gets or sets the image answered.</summary>
        public FileDownloadResult? Logo { get; set; }

        /// <summary>Gets or sets the exception thrown instead of an answer.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and answers the configured image or throws.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The configured image.</returns>
        public Task<FileDownloadResult?> GetLogoAsync(int organizationId)
        {
            Calls++;
            return Failure is null ? Task.FromResult(Logo) : throw Failure;
        }
    }

    /// <summary>
    /// HttpMessageHandler that answers every request with the configured status, media type and body, and records the requested URIs.
    /// </summary>
    public sealed class FakeAcutisLogoHandler: HttpMessageHandler
    {
        /// <summary>Gets or sets the status answered.</summary>
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        /// <summary>Gets or sets the media type answered, or null for none.</summary>
        public string? MediaType { get; set; } = "image/png";

        /// <summary>Gets or sets the body answered.</summary>
        public byte[] Body { get; set; } = [1, 2, 3];

        /// <summary>Gets the requested URIs.</summary>
        public List<Uri> Requests { get; } = [];

        /// <summary>Records the request and answers the configured response.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The configured response.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            Requests.Add(request.RequestUri!);
            var content = new ByteArrayContent(Body);
            if (MediaType is not null)
            {
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(MediaType);
            }

            return Task.FromResult(new HttpResponseMessage(Status) { Content = content });
        }
    }

    /// <summary>
    /// IHttpClientFactory that hands out clients over one FakeAcutisLogoHandler.
    /// </summary>
    /// <param name="handler">The handler.</param>
    public sealed class FakeAcutisHttpClientFactory(FakeAcutisLogoHandler handler): IHttpClientFactory
    {
        /// <summary>Returns a client over the handler (the handler is not disposed with the client).</summary>
        /// <param name="name">The client name.</param>
        /// <returns>The client.</returns>
        public HttpClient CreateClient(string name)
        {
            return new HttpClient(handler, disposeHandler: false);
        }
    }
}
