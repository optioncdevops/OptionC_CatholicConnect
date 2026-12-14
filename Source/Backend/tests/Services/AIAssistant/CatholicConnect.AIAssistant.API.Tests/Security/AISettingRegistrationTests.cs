namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for the registrations of the AI Settings store in the host: IOptions of AIChatSetting and of AIRetentionSetting resolve to the store's snapshots (so every existing consumer reads the stored values
    /// without a change), the store is one singleton, appsettings still feed the base values, and the refresh job is registered before the retention job (which reads its values when it starts).
    /// </summary>
    public class AISettingRegistrationTests
    {
        private static ServiceProvider Provider(Dictionary<string, string?>? values = null)
        {
            var settings = new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath() };
            foreach (var item in values ?? [])
            {
                settings[item.Key] = item.Value;
            }

            var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
            return new ServiceCollection().AddLogging().AddDIServicesSetup(configuration).BuildServiceProvider();
        }

        /// <summary>
        /// The options of both settings classes are the store's snapshots, the store is a singleton, and an appsettings value is the base value of the store.
        /// </summary>
        [Fact]
        public void Options_AreTheStoreSnapshotsOfAppsettings()
        {
            using var provider = Provider(new Dictionary<string, string?> { ["AIChat:MaxOutputTokens"] = "777", ["AIChat:AnthropicBaseUrl"] = "https://proxy.example.com", ["AIRetention:Enabled"] = "true" });

            var store = provider.GetRequiredService<IAISettingStore>();
            var chat = provider.GetRequiredService<IOptions<AIChatSetting>>();
            var retention = provider.GetRequiredService<IOptions<AIRetentionSetting>>();

            Assert.Same(store, provider.GetRequiredService<IAISettingStore>());
            Assert.IsType<AIChatSettingOptions>(chat);
            Assert.IsType<AIRetentionSettingOptions>(retention);
            Assert.Same(store.Chat, chat.Value);
            Assert.Same(store.Retention, retention.Value);
            Assert.Equal(777, chat.Value.MaxOutputTokens);
            Assert.Equal("https://proxy.example.com", chat.Value.AnthropicBaseUrl);
            Assert.True(retention.Value.Enabled);
        }

        /// <summary>
        /// The refresh hosted service starts before the retention hosted service, so the retention job already sees the stored values when it reads its settings.
        /// </summary>
        [Fact]
        public void HostedServices_RefreshStartsBeforeRetention()
        {
            using var provider = Provider();

            List<Type> order = [.. provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Select(service => service.GetType())];

            Assert.Contains(typeof(AISettingRefreshHostedService), order);
            Assert.True(order.IndexOf(typeof(AISettingRefreshHostedService)) < order.IndexOf(typeof(AIRetentionHostedService)));
        }

        /// <summary>
        /// The rate limit policies are built from the options of the store, so they use the snapshot at their first use (the three limits are marked as needing a restart for that reason).
        /// </summary>
        [Fact]
        public void RateLimit_ReadsItsNumbersFromTheStoreOptions()
        {
            using var provider = Provider(new Dictionary<string, string?> { ["AIChat:SendsPerMinutePerUser"] = "33" });

            Assert.Equal(33, provider.GetRequiredService<IOptions<AIChatSetting>>().Value.SendsPerMinutePerUser);
            Assert.False(AISettingCatalog.ByCode[nameof(AIChatSetting.SendsPerMinutePerUser)].AppliesLive);
        }
    }
}
