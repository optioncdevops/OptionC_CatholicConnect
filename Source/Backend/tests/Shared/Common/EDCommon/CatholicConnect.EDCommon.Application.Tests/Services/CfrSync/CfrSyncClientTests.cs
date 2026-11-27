namespace CatholicConnect.EDCommon.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncClient"/> that need no network: when it counts as configured and that a request made without the settings throws before any call is made.
    /// </summary>
    public class CfrSyncClientTests
    {
        private static CfrSyncClient Client(string baseUrl, string clientId, string clientSecret)
        {
            var setting = new CfrSyncSetting { BaseUrl = baseUrl, ClientId = clientId, ClientSecret = clientSecret };
            return new CfrSyncClient(null!, null!, Microsoft.Extensions.Options.Options.Create(setting));
        }

        [Fact]
        public void IsConfigured_AllThreeSettings_IsTrue()
        {
            Assert.True(Client("https://cfr.example.org/", "client", "secret").IsConfigured);
        }

        [Theory]
        [InlineData("", "client", "secret")]
        [InlineData("https://cfr.example.org", "", "secret")]
        [InlineData("https://cfr.example.org", "client", "")]
        [InlineData("  ", "  ", "")]
        public void IsConfigured_AnySettingMissing_IsFalse(string baseUrl, string clientId, string clientSecret)
        {
            Assert.False(Client(baseUrl, clientId, clientSecret).IsConfigured);
        }

        [Fact]
        public async Task SendAsync_NotConfigured_ThrowsBeforeAnyCall()
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Client(string.Empty, string.Empty, string.Empty).SendAsync(HttpMethod.Post, CfrSyncConstants.CreateUserPath, new object()));

            Assert.Equal(EDCommonMessages.CfrSyncNotConfigured, exception.Message);
        }

        [Fact]
        public async Task SendAsync_NullPayload_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Client("https://cfr.example.org", "client", "secret").SendAsync(HttpMethod.Post, CfrSyncConstants.CreateUserPath, null!));
        }
    }
}
