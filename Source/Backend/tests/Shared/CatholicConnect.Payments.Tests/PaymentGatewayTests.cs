namespace CatholicConnect.Payments.Tests
{
    /// <summary>
    /// Tests for the gateways: the fake answers the configured outcomes deterministically; the MattMoney gateway builds the contract call, reads the answer and turns a refusal,
    /// an HTTP error and a transport failure into outcomes, over a fake HttpMessageHandler (no network, no money); the registration picks the implementation and refuses a bad setting.
    /// </summary>
    public class PaymentGatewayTests
    {
        private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer): HttpMessageHandler
        {
            /// <summary>Gets the body of the last request.</summary>
            public string? LastBody { get; private set; }

            /// <summary>Gets the address of the last request.</summary>
            public Uri? LastUri { get; private set; }

            /// <summary>Answers the configured response and records the request.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">Cancels the call.</param>
            /// <returns>The response.</returns>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastUri = request.RequestUri;
                LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
                return answer(request);
            }
        }

        private sealed class ThrowingHandler: HttpMessageHandler
        {
            /// <summary>Fails like a network error.</summary>
            /// <param name="request">The request.</param>
            /// <param name="cancellationToken">Cancels the call.</param>
            /// <returns>Never.</returns>
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                throw new HttpRequestException("network down");
            }
        }

        /// <summary>Creates the fake gateway with the given controls.</summary>
        /// <param name="fake">The controls.</param>
        /// <returns>The fake gateway.</returns>
        private static FakePaymentGateway Fake(FakeGatewaySetting? fake = null)
        {
            return new FakePaymentGateway(Options.Create(new PaymentGatewaySetting { Fake = fake ?? new FakeGatewaySetting() }), TimeProvider.System);
        }

        /// <summary>Creates the MattMoney gateway over a handler.</summary>
        /// <param name="handler">The handler.</param>
        /// <returns>The gateway.</returns>
        private static MattMoneyPaymentGateway MattMoney(HttpMessageHandler handler)
        {
            var client = new HttpClient(handler) { BaseAddress = new Uri("https://mattmoney.example/") };
            return new MattMoneyPaymentGateway(client, Options.Create(new MattMoneyGatewaySetting { AppKey = "app-key" }), TimeProvider.System, NullLogger<MattMoneyPaymentGateway>.Instance);
        }

        /// <summary>Builds a checkout request.</summary>
        /// <returns>The request.</returns>
        private static PaymentCheckoutRequest Request()
        {
            return new PaymentCheckoutRequest { OrgKey = "org-key", PaymentId = 41, PartnerUserId = 9, Amount = 25.50m, ReturnUrl = "https://app.example/return", Email = "a@b.c", FirstName = "A", LastName = "B" };
        }

        /// <summary>The fake opens a page with a deterministic reference by default and refuses or fails on request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fake_Start_AnswersTheConfiguredOutcome()
        {
            var opened = await Fake().StartCheckoutAsync(Request());
            Assert.Equal(PaymentCheckoutOutcome.Opened, opened.Outcome);
            Assert.Equal("https://fake-gateway.invalid/hosted?paymentId=41", opened.ProfileUrl);
            Assert.Equal("FAKE-41", opened.GatewayReference);
            Assert.True(opened.PageExpiresAt > DateTime.UtcNow);

            Assert.Equal(PaymentCheckoutOutcome.Refused, (await Fake(new FakeGatewaySetting { StartOutcome = FakeGatewaySetting.StartRefused }).StartCheckoutAsync(Request())).Outcome);
            Assert.Equal(PaymentCheckoutOutcome.Unavailable, (await Fake(new FakeGatewaySetting { StartOutcome = FakeGatewaySetting.StartUnavailable }).StartCheckoutAsync(Request())).Outcome);
        }

        /// <summary>The fake refunds, declines, fails or has no refund call as configured, and answers the configured status.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fake_RefundAndStatus_AnswerTheConfiguredOutcome()
        {
            var refund = new PaymentRefundRequest { RefundId = 5, PaymentId = 41, GatewayReference = "FAKE-41", Amount = 10m, IdempotencyKey = "RF-5" };

            var done = await Fake().RefundAsync(refund);
            Assert.Equal(PaymentRefundOutcome.Done, done.Outcome);
            Assert.Equal("FAKE-RF-5", done.GatewayRefundReference);
            Assert.Equal(PaymentRefundOutcome.Declined, (await Fake(new FakeGatewaySetting { RefundOutcome = FakeGatewaySetting.RefundDeclined }).RefundAsync(refund)).Outcome);
            Assert.Equal(PaymentRefundOutcome.Unavailable, (await Fake(new FakeGatewaySetting { RefundOutcome = FakeGatewaySetting.RefundUnavailable }).RefundAsync(refund)).Outcome);
            var none = Fake(new FakeGatewaySetting { RefundOutcome = FakeGatewaySetting.RefundNone });
            Assert.Equal(PaymentRefundOutcome.Unsupported, (await none.RefundAsync(refund)).Outcome);
            Assert.False(none.SupportsRefund);
            Assert.True(Fake().SupportsRefund);

            var request = new PaymentStatusRequest { OrgKey = "k", PaymentId = 41 };
            Assert.Equal(PaymentStatusOutcome.Unknown, (await Fake().GetStatusAsync(request)).Outcome);
            Assert.False(Fake().SupportsStatusInquiry);
            var funded = Fake(new FakeGatewaySetting { StatusOutcome = FakeGatewaySetting.StatusFunded });
            var known = await funded.GetStatusAsync(request);
            Assert.Equal(PaymentGatewayStatus.Funded, known.Status);
            Assert.True(funded.SupportsStatusInquiry);
            Assert.Equal(PaymentGatewayStatus.Rejected, (await Fake(new FakeGatewaySetting { StatusOutcome = FakeGatewaySetting.StatusRejected }).GetStatusAsync(request)).Status);
            Assert.Equal(PaymentGatewayStatus.Processing, (await Fake(new FakeGatewaySetting { StatusOutcome = FakeGatewaySetting.StatusProcessing }).GetStatusAsync(request)).Status);
        }

        /// <summary>MattMoney: the call carries the contract fields, an accepted answer opens the page, and the amount, key and payer are in the body only.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MattMoney_Start_Accepted_OpensThePage()
        {
            var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"ResultCode\":0,\"ProfileUrl\":\"https://page.example/p#t\",\"ExpiresOn\":\"2999-01-01T00:00:00Z\"}", Encoding.UTF8, "application/json") });

            var result = await MattMoney(handler).StartCheckoutAsync(Request());

            Assert.Equal(PaymentCheckoutOutcome.Opened, result.Outcome);
            Assert.Equal("https://page.example/p#t", result.ProfileUrl);
            Assert.Equal("/api/MMPayment/MMAccessToken", handler.LastUri!.AbsolutePath);
            Assert.Contains("\"PaymentId\":41", handler.LastBody, StringComparison.Ordinal);
            Assert.Contains("\"Amount\":25.50", handler.LastBody, StringComparison.Ordinal);
            Assert.Contains("\"AppKey\":\"app-key\"", handler.LastBody, StringComparison.Ordinal);
            Assert.Contains("\"RedirectUrl\":\"https://app.example/return\"", handler.LastBody, StringComparison.Ordinal);
            Assert.Contains("\"IsRecurring\":false", handler.LastBody, StringComparison.Ordinal);
        }

        /// <summary>MattMoney: a result code other than 0, a missing page, an HTTP error and a transport failure are Refused, Refused, Unavailable and Unavailable.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MattMoney_Start_RefusedOrDown()
        {
            var refusedCode = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"ResultCode\":2,\"ResultDetail\":\"processor text\",\"ProfileUrl\":\"https://p.example\"}", Encoding.UTF8, "application/json") });
            var noPage = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"ResultCode\":0,\"ProfileUrl\":\"javascript:alert(1)\"}", Encoding.UTF8, "application/json") });
            var serverError = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.BadGateway));

            Assert.Equal(PaymentCheckoutOutcome.Refused, (await MattMoney(refusedCode).StartCheckoutAsync(Request())).Outcome);
            Assert.Equal(PaymentCheckoutOutcome.Refused, (await MattMoney(noPage).StartCheckoutAsync(Request())).Outcome);
            Assert.Equal(PaymentCheckoutOutcome.Unavailable, (await MattMoney(serverError).StartCheckoutAsync(Request())).Outcome);
            Assert.Equal(PaymentCheckoutOutcome.Unavailable, (await MattMoney(new ThrowingHandler()).StartCheckoutAsync(Request())).Outcome);
        }

        /// <summary>MattMoney has no refund call and no status inquiry: both are unsupported and make no request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MattMoney_RefundAndStatus_AreUnsupported()
        {
            var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
            var gateway = MattMoney(handler);

            Assert.False(gateway.SupportsRefund);
            Assert.False(gateway.SupportsStatusInquiry);
            Assert.Equal(PaymentRefundOutcome.Unsupported, (await gateway.RefundAsync(new PaymentRefundRequest())).Outcome);
            Assert.Equal(PaymentStatusOutcome.Unknown, (await gateway.GetStatusAsync(new PaymentStatusRequest())).Outcome);
            Assert.Null(handler.LastUri);
            Assert.Equal("MattMoney", gateway.ProviderName);
        }

        /// <summary>The registration picks the Fake by default, the MattMoney client when selected and complete, and refuses an incomplete MattMoney or an unknown provider.</summary>
        [Fact]
        public void Registration_PicksTheProviderAndValidates()
        {
            static ServiceProvider Build(Dictionary<string, string?> values)
            {
                var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
                return new ServiceCollection().AddLogging().AddPaymentGateway(configuration, "StorePayment").BuildServiceProvider();
            }

            Assert.IsType<FakePaymentGateway>(Build([]).GetRequiredService<IPaymentGateway>());
            Assert.IsType<FakePaymentGateway>(Build(new() { ["StorePayment:Provider"] = "fake" }).GetRequiredService<IPaymentGateway>());

            var complete = new Dictionary<string, string?>
            {
                ["StorePayment:Provider"] = "MattMoney",
                ["StorePayment:CallbackSecret"] = new string('s', 32),
                ["MattMoney:BaseUrl"] = "https://mattmoney.example",
                ["MattMoney:ReturnUrl"] = "https://app.example/return",
                ["MattMoney:AppKey"] = "k",
                ["MattMoney:OrgKeyEncryptionKey"] = new string('e', 32)
            };
            Assert.IsType<MattMoneyPaymentGateway>(Build(complete).GetRequiredService<IPaymentGateway>());

            var missingSecret = new Dictionary<string, string?>(complete) { ["StorePayment:CallbackSecret"] = "short" };
            Assert.Throws<InvalidOperationException>(() => Build(missingSecret));
            var httpBase = new Dictionary<string, string?>(complete) { ["MattMoney:BaseUrl"] = "http://mattmoney.example" };
            Assert.Throws<InvalidOperationException>(() => Build(httpBase));
            Assert.Throws<InvalidOperationException>(() => Build(new() { ["StorePayment:Provider"] = "Other" }));
        }
    }
}
