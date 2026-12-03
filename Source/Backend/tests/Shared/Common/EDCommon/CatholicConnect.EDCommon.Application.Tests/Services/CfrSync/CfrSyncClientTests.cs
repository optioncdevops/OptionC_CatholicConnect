namespace CatholicConnect.EDCommon.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncClient"/> that need no network: when it counts as configured (the base URL and the clients of both CFR products, Event and Donor) and that a
    /// request made without the settings of its product throws before any call is made.
    /// </summary>
    public class CfrSyncClientTests
    {
        private static CfrSyncClient Client(string baseUrl, string eventClientId, string eventSecret, string donorClientId, string donorSecret)
        {
            var setting = new EDCfrSyncSetting
            {
                BaseUrl = baseUrl,
                Event = new EDCfrClientSetting { ClientId = eventClientId, ClientSecret = eventSecret },
                Donor = new EDCfrClientSetting { ClientId = donorClientId, ClientSecret = donorSecret }
            };
            return new CfrSyncClient(null!, null!, Microsoft.Extensions.Options.Options.Create(setting));
        }

        [Fact]
        public void IsConfigured_BaseUrlAndBothProducts_IsTrue()
        {
            Assert.True(Client("https://cfr.example.org/", "event", "secret", "donor", "secret").IsConfigured);
        }

        [Theory]
        [InlineData("", "event", "secret", "donor", "secret")]
        [InlineData("https://cfr.example.org", "", "secret", "donor", "secret")]
        [InlineData("https://cfr.example.org", "event", "", "donor", "secret")]
        [InlineData("https://cfr.example.org", "event", "secret", "", "secret")]
        [InlineData("https://cfr.example.org", "event", "secret", "donor", "")]
        [InlineData("  ", "  ", "", "  ", "")]
        public void IsConfigured_AnySettingOfEitherProductMissing_IsFalse(string baseUrl, string eventClientId, string eventSecret, string donorClientId, string donorSecret)
        {
            Assert.False(Client(baseUrl, eventClientId, eventSecret, donorClientId, donorSecret).IsConfigured);
        }

        [Theory]
        [InlineData(EDApp.Event)]
        [InlineData(EDApp.Donor)]
        public async Task SendAsync_ProductNotConfigured_ThrowsBeforeAnyCall(EDApp product)
        {
            var client = product == EDApp.Event ? Client("https://cfr.example.org", string.Empty, string.Empty, "donor", "secret") : Client("https://cfr.example.org", "event", "secret", string.Empty, string.Empty);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => client.SendAsync(product, HttpMethod.Post, CfrSyncConstants.CreateUserPath, new object()));

            Assert.Equal(EDCommonMessages.CfrSyncNotConfigured, exception.Message);
        }

        [Fact]
        public async Task SendAsync_NullPayload_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Client("https://cfr.example.org", "event", "secret", "donor", "secret").SendAsync(EDApp.Event, HttpMethod.Post, CfrSyncConstants.CreateUserPath, null!));
        }

        [Fact]
        public void ClientOf_ReturnsTheClientOfEachProduct()
        {
            var setting = new EDCfrSyncSetting { Event = new EDCfrClientSetting { ClientId = "event" }, Donor = new EDCfrClientSetting { ClientId = "donor" } };

            Assert.Equal("event", setting.ClientOf(EDApp.Event).ClientId);
            Assert.Equal("donor", setting.ClientOf(EDApp.Donor).ClientId);
        }
    }
}
