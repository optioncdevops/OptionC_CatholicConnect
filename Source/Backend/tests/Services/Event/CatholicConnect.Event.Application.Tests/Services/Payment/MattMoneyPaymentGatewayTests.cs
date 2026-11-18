namespace CatholicConnect.Event.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests for <see cref="MattMoneyPaymentGateway"/>: configured only with both addresses, the access token call the legacy made (path, query, no body), the payment page
    /// address built from the token, and null for a refusal, an answer with no token or a failed call.
    /// </summary>
    public class MattMoneyPaymentGatewayTests
    {
        private sealed class StubHandler(HttpStatusCode status, string body, bool fail = false): HttpMessageHandler
        {
            public Uri? Requested { get; private set; }

            public HttpMethod? Method { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requested = request.RequestUri;
                Method = request.Method;
                return fail ? throw new HttpRequestException("down") : Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
            }
        }

        private static MattMoneyPaymentGateway Gateway(StubHandler handler, string mattMoney = "https://mm.example.org", string portal = "https://events.example.org/")
        {
            return new MattMoneyPaymentGateway(new HttpClient(handler), Options.Create(new MattMoneySetting { BaseUrl = mattMoney }), Options.Create(new EventPortalSetting { PublicBaseUrl = portal }), NullLogger<MattMoneyPaymentGateway>.Instance);
        }

        private static PaymentStartResult Start()
        {
            return new PaymentStartResult { Result = 5, Amount = 75.5m, OrgId = 3, BookingCode = "BK0123456789" };
        }

        [Theory]
        [InlineData("https://mm.example.org", "https://events.example.org/", true)]
        [InlineData("", "https://events.example.org/", false)]
        [InlineData("https://mm.example.org", "", false)]
        public void IsConfigured_NeedsBothAddresses(string mattMoney, string portal, bool expected)
        {
            Assert.Equal(expected, Gateway(new StubHandler(HttpStatusCode.OK, "{}"), mattMoney, portal).IsConfigured);
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_Token_PostsTheLegacyQueryAndReturnsTheProfileAddress()
        {
            var handler = new StubHandler(HttpStatusCode.OK, "{\"ResultCode\":0,\"ResultDetail\":\"tok en\"}");

            string? url = await Gateway(handler).CreatePaymentUrlAsync(Start());

            Assert.Equal(HttpMethod.Post, handler.Method);
            Assert.Equal("https://mm.example.org/api/MMPayment/MMAccessToken?OrgId=3&Amount=75.50&Id=5&RedirectUrl=https%3A%2F%2Fevents.example.org%2Fpayment-return&MMUserId=0&IsCCaccountonly=true", handler.Requested!.AbsoluteUri);
            Assert.Equal("https://mm.example.org/profile?AccessToken=tok%20en", url);
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError, "{}")]
        [InlineData(HttpStatusCode.OK, "{\"ResultCode\":1,\"ResultDetail\":\"\"}")]
        [InlineData(HttpStatusCode.OK, "")]
        public async Task CreatePaymentUrlAsync_RefusalOrNoToken_ReturnsNull(HttpStatusCode status, string body)
        {
            Assert.Null(await Gateway(new StubHandler(status, body)).CreatePaymentUrlAsync(Start()));
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_CallFails_ReturnsNull()
        {
            Assert.Null(await Gateway(new StubHandler(HttpStatusCode.OK, "{}", fail: true)).CreatePaymentUrlAsync(Start()));
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_NullStart_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Gateway(new StubHandler(HttpStatusCode.OK, "{}")).CreatePaymentUrlAsync(null!));
        }
    }
}
