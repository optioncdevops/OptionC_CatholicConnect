namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Organization
{
    /// <summary>
    /// Tests for <see cref="MattMoneyKeyClient"/>: the health check is posted to the configured host with the trimmed key, statusCode 0 accepts, any other answer or an HTTP
    /// error refuses, and an unreadable body refuses.
    /// </summary>
    public sealed class MattMoneyKeyClientTests: IDisposable
    {
        private readonly FakeMattMoneyHandler _handler = new();

        /// <summary>Disposes the fake MattMoney host.</summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private MattMoneyKeyClient Client()
        {
            return new MattMoneyKeyClient(new SingleHandlerClientFactory(_handler), Options.Create(new MattMoneySetting { BaseUrl = "https://mm.test/root" }), NullLogger<MattMoneyKeyClient>.Instance);
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_StatusCodeZero_AcceptsAndPostsTheTrimmedKeyToTheHealthCheck()
        {
            _handler.Answer = "{\"statusCode\":0,\"statusMessage\":\"Success\",\"fuzeResultCode\":0,\"isLive\":false}";

            Assert.True(await Client().CheckOrganizationKeyAsync("  KEY-1  "));

            var (url, body) = Assert.Single(_handler.Requests);
            Assert.Equal("https://mm.test/root/" + MattMoneySetting.HealthCheckPath, url);
            Assert.Equal("{\"OrgKey\":\"KEY-1\"}", body);
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_OtherStatusCode_Refuses()
        {
            _handler.Answer = "{\"statusCode\":2,\"statusMessage\":\"Invalid organization key.\"}";

            Assert.False(await Client().CheckOrganizationKeyAsync("KEY"));
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_HttpError_Refuses()
        {
            _handler.Status = HttpStatusCode.ServiceUnavailable;

            Assert.False(await Client().CheckOrganizationKeyAsync("KEY"));
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_UnreadableBody_Refuses()
        {
            _handler.Answer = "not json";

            Assert.False(await Client().CheckOrganizationKeyAsync("KEY"));
        }

        [Fact]
        public async Task CheckOrganizationKeyAsync_NullKey_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Client().CheckOrganizationKeyAsync(null!));
        }
    }
}
