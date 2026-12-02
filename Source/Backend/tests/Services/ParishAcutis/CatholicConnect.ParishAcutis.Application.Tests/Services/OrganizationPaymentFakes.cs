namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// In-memory IOrganizationPaymentRepository: answers the configured settings and outcome, records the saves and can throw.
    /// </summary>
    public sealed class FakeOrganizationPaymentRepository: IOrganizationPaymentRepository
    {
        /// <summary>Gets or sets the settings answered, or null.</summary>
        public OrganizationPaymentResult? Settings { get; set; } = new() { OrganizationId = 1040, ProviderOrganizationId = 10284, HasOrgKey = true, HasAppKey = true, IsCardEnabled = true };

        /// <summary>Gets or sets the outcome of a save.</summary>
        public int Outcome { get; set; } = (int)OrganizationPaymentOutcome.Saved;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the organisation ids read, in order.</summary>
        public List<int> Reads { get; } = [];

        /// <summary>Gets the saves received, in order.</summary>
        public List<OrganizationPaymentSaveDTO> Saves { get; } = [];

        /// <summary>Records the read and answers Settings.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The settings.</returns>
        public Task<OrganizationPaymentResult?> GetOrganizationPaymentAsync(int organizationId)
        {
            Calls++;
            Reads.Add(organizationId);
            return Throws ? throw new InvalidOperationException(nameof(GetOrganizationPaymentAsync)) : Task.FromResult(Settings);
        }

        /// <summary>Records the save and answers Outcome.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public Task<OrganizationPaymentSaveResult> SaveOrganizationPaymentAsync(OrganizationPaymentSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Calls++;
            Saves.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(SaveOrganizationPaymentAsync)) : Task.FromResult(new OrganizationPaymentSaveResult { Outcome = Outcome, OrganizationId = input.OrganizationId, CanPay = input.IsCardEnabled || input.IsAchEnabled });
        }
    }

    /// <summary>
    /// In-memory IMattMoneyKeyClient: answers the configured verdict, records the keys checked and can throw a transport failure.
    /// </summary>
    public sealed class FakeMattMoneyKeyClient: IMattMoneyKeyClient
    {
        /// <summary>Gets or sets a value indicating whether MattMoney accepts the key.</summary>
        public bool Accepts { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the call fails as if MattMoney could not be reached.</summary>
        public bool Unreachable { get; set; }

        /// <summary>Gets the keys checked, in order.</summary>
        public List<string> Checked { get; } = [];

        /// <summary>Records the key and answers Accepts, or throws HttpRequestException.</summary>
        /// <param name="orgKey">The key.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured verdict.</returns>
        public Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            Checked.Add(orgKey);
            return Unreachable ? throw new HttpRequestException(nameof(CheckOrganizationKeyAsync)) : Task.FromResult(Accepts);
        }
    }

    /// <summary>
    /// A fake MattMoney host: records every request (URL and body) and answers the configured status and JSON body.
    /// </summary>
    public sealed class FakeMattMoneyHandler: HttpMessageHandler
    {
        /// <summary>Gets the requests seen: URL and body.</summary>
        public List<(string Url, string Body)> Requests { get; } = [];

        /// <summary>Gets or sets the HTTP status answered.</summary>
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        /// <summary>Gets or sets the JSON body answered.</summary>
        public string Answer { get; set; } = "{}";

        /// <summary>Records the request and answers.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.RequestUri!.ToString(), body));
            return new HttpResponseMessage(Status) { Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }

    /// <summary>
    /// An HTTP client factory that hands out clients over one handler.
    /// </summary>
    /// <param name="handler">The handler every client uses.</param>
    public sealed class SingleHandlerClientFactory(HttpMessageHandler handler): IHttpClientFactory
    {
        /// <summary>Creates a client over the handler; the handler is not disposed with the client.</summary>
        /// <param name="name">The client name.</param>
        /// <returns>The client.</returns>
        public HttpClient CreateClient(string name)
        {
            return new HttpClient(handler, false);
        }
    }
}
