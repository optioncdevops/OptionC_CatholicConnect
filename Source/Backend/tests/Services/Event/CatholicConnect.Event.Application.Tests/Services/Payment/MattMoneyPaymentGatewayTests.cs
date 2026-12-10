namespace CatholicConnect.Event.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests for <see cref="MattMoneyPaymentGateway"/>: configured only with the address and the key passphrase, no call without an active card key, the account call and the sale
    /// it makes (paths, keys, amount, reference), approval, declines (HTTP 400, status code, no token, no transaction) and a thrown HttpRequestException for a failed call.
    /// </summary>
    public class MattMoneyPaymentGatewayTests
    {
        private const string Passphrase = "0123456789abcdef0123456789abcdef";

        /// <summary>
        /// A message handler that answers in turn the configured status and body, or fails like a down provider, and remembers every request and body it was given.
        /// </summary>
        /// <param name="answers">The status and body of each call, in order.</param>
        /// <param name="fail">When true the call throws an <see cref="HttpRequestException"/>.</param>
        private sealed class StubHandler(IReadOnlyList<(HttpStatusCode Status, string Body)> answers, bool fail = false): HttpMessageHandler
        {
            /// <summary>Gets the addresses requested, in order.</summary>
            public List<string> Paths { get; } = [];

            /// <summary>Gets the bodies sent, in order.</summary>
            public List<string> Bodies { get; } = [];

            /// <summary>
            /// Remembers the request and answers as configured.
            /// </summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The configured answer.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Paths.Add(request.RequestUri!.AbsolutePath);
                Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
                if (fail)
                {
                    throw new HttpRequestException("down");
                }

                var (status, body) = answers[Math.Min(Paths.Count - 1, answers.Count - 1)];
                return new HttpResponseMessage(status) { Content = new StringContent(body) };
            }
        }

        /// <summary>
        /// A fake of the key repository.
        /// </summary>
        private sealed class FakeProviders: IPaymentProviderRepository
        {
            /// <summary>Gets or sets the keys answered (null: none).</summary>
            public PaymentOrganizationKeyResult? Key { get; set; } = new() { OrganizationId = 3, OrgKey = "org-key", AppKey = "app-key", IsActive = true, IsCardEnabled = true };

            /// <summary>Gets the last query received.</summary>
            public PaymentOrganizationKeyQueryDTO? Asked { get; private set; }

            /// <summary>Records the query and returns the configured keys.</summary>
            /// <param name="query">The query.</param>
            /// <returns>The configured keys.</returns>
            public Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
            {
                Asked = query;
                return Task.FromResult(Key);
            }
        }

        private static MattMoneyPaymentGateway Gateway(StubHandler handler, FakeProviders providers, string baseUrl = "https://mm.example.org")
        {
            return new MattMoneyPaymentGateway(new HttpClient(handler) { BaseAddress = new Uri("https://mm.example.org/") }, providers, Options.Create(new MattMoneySetting { BaseUrl = baseUrl, OrgKeyEncryptionKey = Passphrase }), NullLogger<MattMoneyPaymentGateway>.Instance);
        }

        private static CardChargeDTO Charge()
        {
            return new CardChargeDTO { Card = new CardPaymentDTO { CardType = 4, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = 2099, Cvv = "123", HolderFirstName = " Ann ", HolderLastName = "Lee" }, PaymentId = 5, Amount = 75.5m, OrganizationId = 3, Email = "ann@x.org" };
        }

        private static (HttpStatusCode, string) Ok(string body)
        {
            return (HttpStatusCode.OK, body);
        }

        [Theory]
        [InlineData("https://mm.example.org", true)]
        [InlineData("", false)]
        public void IsConfigured_NeedsTheAddressAndThePassphrase(string baseUrl, bool expected)
        {
            Assert.Equal(expected, Gateway(new StubHandler([Ok("{}")]), new FakeProviders(), baseUrl).IsConfigured);
        }

        [Fact]
        public async Task ChargeCardAsync_Approved_TokenisesThenSellsAndReturnsTheTransactionReference()
        {
            var handler = new StubHandler([Ok("{\"statusCode\":0,\"token\":\"tok-1\",\"token_SF\":\"sf-1\"}"), Ok("{\"statusCode\":0,\"transRefID\":9001,\"fuzeID\":7}")]);
            var providers = new FakeProviders();

            var result = await Gateway(handler, providers).ChargeCardAsync(Charge());

            Assert.Equal(CardChargeStatus.Approved, result.Status);
            Assert.Equal("9001", result.ProviderReference);
            Assert.Equal(["/api/CreateCCAccount", "/api/CCSale"], handler.Paths);
            Assert.Equal((3, Passphrase), (providers.Asked!.OrganizationId, providers.Asked.EncryptionKey));
            Assert.Contains("\"OrgKey\":\"org-key\"", handler.Bodies[0]);
            Assert.Contains("\"AppKey\":\"app-key\"", handler.Bodies[0]);
            Assert.Contains("\"FirstName\":\"Ann\"", handler.Bodies[0]);
            Assert.Contains("\"CVV\":\"123\"", handler.Bodies[0]);
            Assert.Contains("\"Token\":\"tok-1\"", handler.Bodies[1]);
            Assert.Contains("\"Token_SF\":\"sf-1\"", handler.Bodies[1]);
            Assert.Contains("\"Amount\":75.5", handler.Bodies[1]);
            Assert.Contains("\"Custom1\":\"EVT-5\"", handler.Bodies[1]);
            Assert.Contains("\"ReferenceNumber\":5", handler.Bodies[1]);
            Assert.DoesNotContain("4111111111111111", handler.Bodies[1]);
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public async Task ChargeCardAsync_KeyNotActiveOrCardNotEnabled_IsNotAcceptedWithoutACall(bool active, bool cardEnabled)
        {
            var handler = new StubHandler([Ok("{}")]);
            var providers = new FakeProviders { Key = new PaymentOrganizationKeyResult { OrgKey = "org-key", IsActive = active, IsCardEnabled = cardEnabled } };

            var result = await Gateway(handler, providers).ChargeCardAsync(Charge());

            Assert.Equal(CardChargeStatus.NotAccepted, result.Status);
            Assert.Empty(handler.Paths);
        }

        [Fact]
        public async Task ChargeCardAsync_NoKeyOrNoDecryptedOrgKey_IsNotAccepted()
        {
            var handler = new StubHandler([Ok("{}")]);

            var none = await Gateway(handler, new FakeProviders { Key = null }).ChargeCardAsync(Charge());
            var undecrypted = await Gateway(handler, new FakeProviders { Key = new PaymentOrganizationKeyResult { OrgKey = null, IsActive = true, IsCardEnabled = true } }).ChargeCardAsync(Charge());

            Assert.Equal(CardChargeStatus.NotAccepted, none.Status);
            Assert.Equal(CardChargeStatus.NotAccepted, undecrypted.Status);
            Assert.Empty(handler.Paths);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "{\"statusCode\":2,\"statusMessage\":\"Invalid card\"}")]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":1,\"statusMessage\":\"Invalid card\"}")]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":0,\"token\":\"\"}")]
        public async Task ChargeCardAsync_AccountRefused_IsDeclinedAndNoSaleIsMade(HttpStatusCode status, string body)
        {
            var handler = new StubHandler([(status, body)]);

            var result = await Gateway(handler, new FakeProviders()).ChargeCardAsync(Charge());

            Assert.Equal(CardChargeStatus.Declined, result.Status);
            Assert.Single(handler.Paths);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "{\"statusCode\":2,\"statusMessage\":\"Insufficient funds\"}", "Insufficient funds")]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":1,\"statusMessage\":\"Declined\"}", "Declined")]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":0,\"transRefID\":0}", null)]
        public async Task ChargeCardAsync_SaleRefusedOrWithoutTransaction_IsDeclinedWithoutAReference(HttpStatusCode status, string body, string? details)
        {
            var handler = new StubHandler([Ok("{\"statusCode\":0,\"token\":\"tok-1\"}"), (status, body)]);

            var result = await Gateway(handler, new FakeProviders()).ChargeCardAsync(Charge());

            Assert.Equal(CardChargeStatus.Declined, result.Status);
            Assert.Null(result.ProviderReference);
            Assert.Equal(details, result.Details);
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.BadGateway)]
        public async Task ChargeCardAsync_ProviderServerError_Throws(HttpStatusCode status)
        {
            var handler = new StubHandler([(status, string.Empty)]);

            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway(handler, new FakeProviders()).ChargeCardAsync(Charge()));
        }

        [Fact]
        public async Task ChargeCardAsync_ProviderDown_Throws()
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway(new StubHandler([Ok("{}")], fail: true), new FakeProviders()).ChargeCardAsync(Charge()));
        }

        [Fact]
        public async Task ChargeCardAsync_LongEmail_IsNotSent()
        {
            var handler = new StubHandler([Ok("{\"statusCode\":0,\"token\":\"tok-1\"}"), Ok("{\"statusCode\":0,\"transRefID\":1}")]);
            var charge = Charge();
            charge.Email = new string('a', PaymentProviderText.EmailMaxLength) + "@x.org";

            await Gateway(handler, new FakeProviders()).ChargeCardAsync(charge);

            Assert.DoesNotContain("aaaa", handler.Bodies[0]);
            Assert.Contains("\"EmailAddress\":null", handler.Bodies[0]);
        }
    }
}
