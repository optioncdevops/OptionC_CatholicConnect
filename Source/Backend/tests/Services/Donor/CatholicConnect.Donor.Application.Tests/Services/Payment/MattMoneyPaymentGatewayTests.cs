namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of MattMoneyPaymentGateway against a fake MattMoney host (contract v3): the paths and bodies of the partner calls, the statuses
    /// answered (card Funded, bank Processing, declined Rejected with MattMoney's message), a missing OrgKey, HTTP 400 as a refusal and any other
    /// HTTP error thrown, and the health check of an OrgKey.
    /// </summary>
    public sealed class MattMoneyPaymentGatewayTests: IDisposable
    {
        private readonly FakeMattMoneyHandler _handler = new();

        private readonly FakePaymentProviderRepository _providers = new();

        /// <summary>Builds the gateway on the fake host.</summary>
        /// <returns>The gateway.</returns>
        private MattMoneyPaymentGateway Gateway()
        {
            var client = new HttpClient(_handler) { BaseAddress = new Uri("https://mattmoney.test/") };
            return new MattMoneyPaymentGateway(client, _providers, Options.Create(new MattMoneySetting { Enabled = true, BaseUrl = "https://mattmoney.test/", OrgKeyEncryptionKey = new string('k', 40) }), NullLogger<MattMoneyPaymentGateway>.Instance);
        }

        /// <summary>A stored card of organisation 1040.</summary>
        /// <param name="methodType">The method type.</param>
        /// <returns>The method.</returns>
        private static PaymentMethodChargeResult Method(int methodType)
        {
            return new PaymentMethodChargeResult { PaymentMethodId = 31, OrganizationId = 1040, MethodType = methodType, Token = "TOKEN-1", TokenSf = "", CardType = methodType == PaymentLimits.MethodCard ? PaymentLimits.CardVisa : null, Last4 = "1111" };
        }

        /// <summary>Disposes the fake host.</summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        /// <summary>CanPay is true only with a MattMoney organisation id above 0.</summary>
        [Fact]
        public void CanPay_NeedsAProviderOrganization()
        {
            Assert.True(Gateway().CanPay(new PaymentSetupResult { ProviderOrganizationId = 900 }));
            Assert.False(Gateway().CanPay(new PaymentSetupResult { ProviderOrganizationId = 0 }));
            Assert.False(Gateway().CanPay(new PaymentSetupResult()));
        }

        /// <summary>A card sale posts api/CCSale with the OrgKey, AppKey, token, card type, amount and our reference, and is Funded.</summary>
        [Fact]
        public async Task ChargeAsync_Card_IsFundedWithReferences()
        {
            _handler.Answer = "{\"transRefID\":313991068495010,\"fuzeID\":57,\"statusCode\":0,\"statusMessage\":\"Success\"}";

            var result = await Gateway().ChargeAsync(new PaymentChargeDTO { DonationId = 501, Amount = 49.99m, OrganizationId = 1040, Method = Method(PaymentLimits.MethodCard), Email = "donor@example.com" });

            Assert.Equal(((int)PaymentStatus.Funded, "313991068495010", 57L), (result.PaymentStatusId, result.ProviderReference, result.ProviderFuzeId!.Value));
            var request = Assert.Single(_handler.Requests);
            Assert.Equal(MattMoneySetting.CardSalePath, request.Path);
            var body = JsonDocument.Parse(request.Body).RootElement;
            Assert.Equal(("ORG-KEY", "APP-KEY", "TOKEN-1", 4, 49.99m, "DON-501", 501), (body.GetProperty("OrgKey").GetString(), body.GetProperty("AppKey").GetString(), body.GetProperty("Token").GetString(), body.GetProperty("CardType").GetInt32(), body.GetProperty("Amount").GetDecimal(), body.GetProperty("Custom1").GetString(), body.GetProperty("ReferenceNumber").GetInt32()));
            Assert.Equal(JsonValueKind.Null, body.GetProperty("Token_SF").ValueKind);
        }

        /// <summary>A bank sale posts api/ACHSale without a card type and is Processing (the webhook settles it).</summary>
        [Fact]
        public async Task ChargeAsync_Bank_IsProcessing()
        {
            _handler.Answer = "{\"transRefID\":5388,\"fuzeID\":5388,\"statusCode\":0,\"statusMessage\":\"Success\"}";

            var result = await Gateway().ChargeAsync(new PaymentChargeDTO { DonationId = 502, Amount = 10m, OrganizationId = 1040, Method = Method(PaymentLimits.MethodECheck) });

            Assert.Equal(((int)PaymentStatus.Processing, "5388"), (result.PaymentStatusId, result.ProviderReference));
            var request = Assert.Single(_handler.Requests);
            Assert.Equal(MattMoneySetting.BankSalePath, request.Path);
            Assert.False(JsonDocument.Parse(request.Body).RootElement.TryGetProperty("CardType", out _));
        }

        /// <summary>A decline is Rejected with MattMoney's message.</summary>
        [Fact]
        public async Task ChargeAsync_Declined_IsRejectedWithTheMessage()
        {
            _handler.Answer = "{\"transRefID\":0,\"fuzeID\":0,\"statusCode\":1,\"statusMessage\":\"Payment failed\"}";

            var result = await Gateway().ChargeAsync(new PaymentChargeDTO { DonationId = 503, Amount = 10m, OrganizationId = 1040, Method = Method(PaymentLimits.MethodCard) });

            Assert.Equal(((int)PaymentStatus.Rejected, "Payment failed", string.Empty), (result.PaymentStatusId, result.FailedReason, result.ProviderReference));
        }

        /// <summary>HTTP 400 (MattMoney's validation) is a refusal with its message, not an exception.</summary>
        [Fact]
        public async Task ChargeAsync_BadRequest_IsRejected()
        {
            _handler.Status = HttpStatusCode.BadRequest;
            _handler.Answer = "{\"statusCode\":400,\"statusMessage\":\"Token is required.\"}";

            var result = await Gateway().ChargeAsync(new PaymentChargeDTO { DonationId = 504, Amount = 10m, OrganizationId = 1040, Method = Method(PaymentLimits.MethodCard) });

            Assert.Equal(((int)PaymentStatus.Rejected, "Token is required."), (result.PaymentStatusId, result.FailedReason));
        }

        /// <summary>Any other HTTP error throws, so nothing is applied.</summary>
        [Fact]
        public async Task ChargeAsync_ServerError_Throws()
        {
            _handler.Status = HttpStatusCode.TooManyRequests;

            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway().ChargeAsync(new PaymentChargeDTO { DonationId = 505, Amount = 10m, OrganizationId = 1040, Method = Method(PaymentLimits.MethodCard) }));
        }

        /// <summary>No usable OrgKey: Rejected "Online Payment Is Not Available For This Organization." without a call.</summary>
        [Fact]
        public async Task ChargeAsync_NoKey_IsRejectedWithoutACall()
        {
            _providers.Key = null;

            var result = await Gateway().ChargeAsync(new PaymentChargeDTO { DonationId = 506, Amount = 10m, OrganizationId = 1040, Method = Method(PaymentLimits.MethodCard) });

            Assert.Equal(((int)PaymentStatus.Rejected, DonorMessages.PaymentNotAvailable), (result.PaymentStatusId, result.FailedReason));
            Assert.Empty(_handler.Requests);
        }

        /// <summary>A card is stored with api/CreateCCAccount (CVV sent as CVV) and its tokens answered; an empty token_SF becomes null.</summary>
        [Fact]
        public async Task CreateAccountAsync_Card_ReturnsTheTokens()
        {
            _handler.Answer = "{\"token\":\"TOK-CC\",\"token_SF\":\"\",\"transrefid\":0,\"statusCode\":0,\"statusMessage\":\"Success\"}";

            var result = await Gateway().CreateAccountAsync(new PaymentAccountRequestDTO { OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, HolderFirstName = "Jane", HolderLastName = "Doe", CardType = 4, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = 2030, Cvv = "123", Email = "jane@example.com" });

            Assert.Equal((true, "TOK-CC"), (result.IsCreated, result.Token));
            Assert.Null(result.TokenSf);
            var request = Assert.Single(_handler.Requests);
            Assert.Equal(MattMoneySetting.CreateCardAccountPath, request.Path);
            var body = JsonDocument.Parse(request.Body).RootElement;
            Assert.Equal(("4111111111111111", "123", 12, 2030), (body.GetProperty("CardNumber").GetString(), body.GetProperty("CVV").GetString(), body.GetProperty("ExpirationMonth").GetInt32(), body.GetProperty("ExpirationYear").GetInt32()));
        }

        /// <summary>A bank account is stored with api/CreateACHAccount as Checking with its holder type; a refusal carries MattMoney's message.</summary>
        [Fact]
        public async Task CreateAccountAsync_Bank_RefusedWithTheMessage()
        {
            _handler.Answer = "{\"statusCode\":1,\"statusMessage\":\"Invalid account details!\"}";

            var result = await Gateway().CreateAccountAsync(new PaymentAccountRequestDTO { OrganizationId = 1040, MethodType = PaymentLimits.MethodECheck, HolderFirstName = "Jane", HolderLastName = "Doe", AchHolderType = 1, RoutingNumber = "011000015", AccountNumber = "000123456789" });

            Assert.Equal((false, "Invalid account details!"), (result.IsCreated, result.FailedReason));
            var body = JsonDocument.Parse(Assert.Single(_handler.Requests).Body).RootElement;
            Assert.Equal(("011000015", "000123456789", 0, 1), (body.GetProperty("RoutingNo").GetString(), body.GetProperty("AccountNo").GetString(), body.GetProperty("ACHType").GetInt32(), body.GetProperty("ACHAccountHolderType").GetInt32()));
        }

        /// <summary>A refund posts api/CCRefund with the sale's references and the full amount; a void of a bank debit posts api/ACHVoid.</summary>
        [Fact]
        public async Task ReverseAsync_PicksThePathAndSendsTheReferences()
        {
            _handler.Answer = "{\"transRefID\":313991068494888,\"fuzeID\":44,\"statusCode\":0,\"statusMessage\":\"Refund is done successfully.\"}";
            var source = new PaymentReversalSourceResult { DonationId = 501, Amount = 25m, ProviderReference = "313991068494501", ProviderFuzeId = 42, OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, Token = "TOKEN-1" };

            var refund = await Gateway().ReverseAsync(new PaymentReversalRequestDTO { Kind = PaymentLimits.ReversalRefund, Source = source });
            source.MethodType = PaymentLimits.MethodECheck;
            await Gateway().ReverseAsync(new PaymentReversalRequestDTO { Kind = PaymentLimits.ReversalVoid, Source = source });

            Assert.Equal((0, "313991068494888", 44L), (refund.StatusCode, refund.ProviderReference, refund.ProviderFuzeId!.Value));
            Assert.Equal([MattMoneySetting.CardRefundPath, MattMoneySetting.BankVoidPath], _handler.Requests.Select(request => request.Path));
            var body = JsonDocument.Parse(_handler.Requests[0].Body).RootElement;
            Assert.Equal((313991068494501L, 42L, 25m), (body.GetProperty("TransRefID").GetInt64(), body.GetProperty("FuzeID").GetInt64(), body.GetProperty("Amount").GetDecimal()));
        }

        /// <summary>The health check accepts a key with statusCode 0 and refuses another answer or an HTTP error.</summary>
        [Fact]
        public async Task CheckOrganizationKeyAsync_FollowsTheHealthCheck()
        {
            _handler.Answer = "{\"statusCode\":0,\"statusMessage\":\"Success\",\"fuzeResultCode\":0,\"isLive\":false}";
            Assert.True(await Gateway().CheckOrganizationKeyAsync("KEY"));
            Assert.Equal(MattMoneySetting.HealthCheckPath, _handler.Requests[0].Path);

            _handler.Answer = "{\"statusCode\":2,\"statusMessage\":\"Invalid organization key.\"}";
            Assert.False(await Gateway().CheckOrganizationKeyAsync("KEY"));

            _handler.Status = HttpStatusCode.ServiceUnavailable;
            Assert.False(await Gateway().CheckOrganizationKeyAsync("KEY"));
        }
    }

    /// <summary>
    /// A fake MattMoney host for MattMoneyPaymentGateway: records every request (path and JSON body) and answers the configured status and body.
    /// </summary>
    public sealed class FakeMattMoneyHandler: HttpMessageHandler
    {
        /// <summary>Gets the recorded requests: path and body.</summary>
        public List<(string Path, string Body)> Requests { get; } = [];

        /// <summary>Gets or sets the HTTP status answered.</summary>
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        /// <summary>Gets or sets the JSON body answered.</summary>
        public string Answer { get; set; } = "{}";

        /// <summary>Records the request and answers.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.RequestUri!.AbsolutePath.TrimStart('/'), body));
            return new HttpResponseMessage(Status) { Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }
}
