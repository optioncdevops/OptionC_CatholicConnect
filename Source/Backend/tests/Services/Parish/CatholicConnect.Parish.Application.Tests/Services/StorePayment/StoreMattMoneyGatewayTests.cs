namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests of StoreMattMoneyGateway against a stub MattMoney host (the health check of an Organization Key: statusCode 0 accepted, anything else or an HTTP error not accepted, the key trimmed and sent as the
    /// OrgKey) and of StoreFakeGateway (accepts every key except one that starts with INVALID).
    /// </summary>
    public sealed class StoreMattMoneyGatewayTests
    {
        /// <summary>
        /// A message handler that answers a fixed status and body and remembers the path and body of every request it was given.
        /// </summary>
        /// <param name="status">The status code of the answer.</param>
        /// <param name="body">The body of the answer.</param>
        private sealed class StubHandler(HttpStatusCode status, string body): HttpMessageHandler
        {
            /// <summary>Gets the paths of the requests.</summary>
            public List<string> Paths { get; } = [];

            /// <summary>Gets the bodies of the requests.</summary>
            public List<string> Bodies { get; } = [];

            /// <summary>
            /// Remembers the request and answers as configured.
            /// </summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The configured answer.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Paths.Add(request.RequestUri!.AbsolutePath.TrimStart('/'));
                Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
                return new HttpResponseMessage(status) { Content = new StringContent(body) };
            }
        }

        private static StoreMattMoneyGateway Gateway(StubHandler handler)
        {
            return new StoreMattMoneyGateway(new HttpClient(handler) { BaseAddress = new Uri("https://mm.example.org/") }, NullLogger<StoreMattMoneyGateway>.Instance);
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_KnownKey_PostsTheHealthCheckAndIsAccepted()
        {
            var handler = new StubHandler(HttpStatusCode.OK, "{\"statusCode\":0,\"statusMessage\":\"Healthy\"}");

            bool accepted = await Gateway(handler).CheckOrganizationKeyAsync("  ORG-KEY  ");

            Assert.True(accepted);
            Assert.Equal(StorePaymentLimits.HealthCheckPath, Assert.Single(handler.Paths));
            Assert.Equal("ORG-KEY", JsonDocument.Parse(Assert.Single(handler.Bodies)).RootElement.GetProperty("OrgKey").GetString());
        }

        [Theory]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":1,\"statusMessage\":\"Unknown key\"}")]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":2}")]
        [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
        [InlineData(HttpStatusCode.BadRequest, "{\"statusCode\":2}")]
        public async Task CheckOrganizationKeyAsync_UnknownKeyOrErrorAnswer_IsNotAccepted(HttpStatusCode status, string body)
        {
            Assert.False(await Gateway(new StubHandler(status, body)).CheckOrganizationKeyAsync("ORG-KEY"));
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_NullKey_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Gateway(new StubHandler(HttpStatusCode.OK, "{}")).CheckOrganizationKeyAsync(null!));
        }

        [Theory]
        [InlineData("ORG-KEY", true)]
        [InlineData("  anything  ", true)]
        [InlineData("INVALID-KEY", false)]
        [InlineData("  INVALID", false)]
        public async Task FakeGateway_AcceptsEveryKeyExceptOneThatStartsWithInvalid(string key, bool expected)
        {
            Assert.Equal(expected, await new StoreFakeGateway().CheckOrganizationKeyAsync(key));
        }

        private static StorePaymentAccountRequestDTO CardRequest()
        {
            return new StorePaymentAccountRequestDTO { MethodType = StorePaymentLimits.MethodCard, HolderFirstName = " Mary ", HolderLastName = "Smith", CardType = StorePaymentLimits.CardVisa, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = 2030, Cvv = "123", OrgKey = "ORG", AppKey = "APP", Email = "mary@example.org" };
        }

        [Fact]
        public async Task CreateAccountAsync_Card_PostsTheCardAndAnswersTheToken()
        {
            var handler = new StubHandler(HttpStatusCode.OK, "{\"statusCode\":0,\"token\":\"tok-1\",\"token_SF\":\"sf-1\"}");

            var answer = await Gateway(handler).CreateAccountAsync(CardRequest());

            Assert.True(answer.IsCreated);
            Assert.Equal("tok-1", answer.Token);
            Assert.Equal("sf-1", answer.TokenSf);
            Assert.Equal(StorePaymentLimits.CreateCardAccountPath, Assert.Single(handler.Paths));
            var body = JsonDocument.Parse(Assert.Single(handler.Bodies)).RootElement;
            Assert.Equal("Mary", body.GetProperty("FirstName").GetString());
            Assert.Equal("123", body.GetProperty("CVV").GetString());
            Assert.Equal("APP", body.GetProperty("AppKey").GetString());
        }

        [Fact]
        public async Task CreateAccountAsync_BankAccount_PostsTheBankAccount()
        {
            var handler = new StubHandler(HttpStatusCode.OK, "{\"statusCode\":0,\"token\":\"tok-2\"}");
            var request = CardRequest();
            request.MethodType = StorePaymentLimits.MethodECheck;
            request.RoutingNumber = "021000021";
            request.AccountNumber = "123456789";

            var answer = await Gateway(handler).CreateAccountAsync(request);

            Assert.True(answer.IsCreated);
            Assert.Null(answer.TokenSf);
            Assert.Equal(StorePaymentLimits.CreateBankAccountPath, Assert.Single(handler.Paths));
            Assert.Equal("021000021", JsonDocument.Parse(Assert.Single(handler.Bodies)).RootElement.GetProperty("RoutingNo").GetString());
        }

        [Theory]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":1,\"statusMessage\":\"Bad card\"}")]
        [InlineData(HttpStatusCode.OK, "{\"statusCode\":0}")]
        [InlineData(HttpStatusCode.BadRequest, "{\"statusCode\":2,\"statusMessage\":\"Invalid\"}")]
        public async Task CreateAccountAsync_RefusedAnswer_IsNotCreated(HttpStatusCode status, string body)
        {
            var answer = await Gateway(new StubHandler(status, body)).CreateAccountAsync(CardRequest());

            Assert.False(answer.IsCreated);
            Assert.False(string.IsNullOrWhiteSpace(answer.FailedReason));
        }

        [Fact]
        public async Task CreateAccountAsync_ServerError_Throws()
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway(new StubHandler(HttpStatusCode.ServiceUnavailable, "{}")).CreateAccountAsync(CardRequest()));
        }

        [Theory]
        [InlineData(StorePaymentLimits.MethodCard, StorePaymentLimits.CardSalePath, false)]
        [InlineData(StorePaymentLimits.MethodECheck, StorePaymentLimits.BankSalePath, true)]
        public async Task ChargeAsync_Approved_FundsACardAndLeavesABankDebitProcessing(int method, string path, bool processing)
        {
            var handler = new StubHandler(HttpStatusCode.OK, "{\"statusCode\":0,\"transRefID\":9001,\"fuzeID\":5}");

            var answer = await Gateway(handler).ChargeAsync(new StorePaymentChargeDTO { AttemptId = 41, Amount = 25.50m, MethodType = method, CardType = StorePaymentLimits.CardVisa, OrgKey = "ORG", AppKey = "APP", Token = "tok-1", TokenSf = "sf-1" });

            Assert.True(answer.IsApproved);
            Assert.Equal(processing, answer.IsProcessing);
            Assert.Equal("9001", answer.ProviderReference);
            Assert.Equal(path, Assert.Single(handler.Paths));
            var body = JsonDocument.Parse(Assert.Single(handler.Bodies)).RootElement;
            Assert.Equal(25.50m, body.GetProperty("Amount").GetDecimal());
            Assert.Equal("STO-41", body.GetProperty("Custom1").GetString());
            Assert.Equal(method == StorePaymentLimits.MethodCard, body.TryGetProperty("CardType", out _));
        }

        [Fact]
        public async Task ChargeAsync_DeclinedAndServerError_AreARefusalAndAnException()
        {
            var request = new StorePaymentChargeDTO { AttemptId = 41, Amount = 5m, MethodType = StorePaymentLimits.MethodCard, OrgKey = "ORG", AppKey = "APP", Token = "t" };

            var declined = await Gateway(new StubHandler(HttpStatusCode.OK, "{\"statusCode\":1,\"statusMessage\":\"Declined\"}")).ChargeAsync(request);

            Assert.False(declined.IsApproved);
            Assert.Equal("Declined", declined.FailedReason);
            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway(new StubHandler(HttpStatusCode.InternalServerError, "{}")).ChargeAsync(request));
        }

        [Fact]
        public async Task FakeGateway_ChargesACardAndDeclinesANumberThatEndsWith0002()
        {
            var fake = new StoreFakeGateway();
            var ok = await fake.CreateAccountAsync(CardRequest());
            var bad = CardRequest();
            bad.CardNumber = "4000000000000002";
            var declined = await fake.CreateAccountAsync(bad);

            var approved = await fake.ChargeAsync(new StorePaymentChargeDTO { AttemptId = 3, MethodType = StorePaymentLimits.MethodECheck, Token = ok.Token });
            var refused = await fake.ChargeAsync(new StorePaymentChargeDTO { AttemptId = 3, MethodType = StorePaymentLimits.MethodCard, Token = declined.Token });

            Assert.True(approved.IsApproved);
            Assert.True(approved.IsProcessing);
            Assert.False(refused.IsApproved);
        }

        [Fact]
        public async Task FakeGateway_NullKey_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => new StoreFakeGateway().CheckOrganizationKeyAsync(null!));
        }
    }
}
