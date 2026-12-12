namespace CatholicConnect.AIAssistant.Application.Tests.Services.AISetting
{
    /// <summary>
    /// Tests for <see cref="AISettingStore"/>, <see cref="AISettingSnapshot"/> and the two IOptions wrappers: the precedence database over appsettings over code default, the immutable snapshot replaced on a
    /// refresh, the last good values kept when the database cannot be read, the invalid stored values ignored and counted, and the wrappers that let every existing consumer keep reading options.Value.
    /// </summary>
    public class AISettingStoreTests
    {
        private readonly FakeAISettingRepository _repository = new();
        private readonly CapturingLogger<AISettingStore> _logger = new();

        private AISettingStore Store(Action<AIChatSetting>? chat = null, Action<AIRetentionSetting>? retention = null)
        {
            var chatFactory = new OptionsFactory<AIChatSetting>([new ConfigureOptions<AIChatSetting>(options => chat?.Invoke(options))], []);
            var retentionFactory = new OptionsFactory<AIRetentionSetting>([new ConfigureOptions<AIRetentionSetting>(options => retention?.Invoke(options))], []);
            return new AISettingStore(new FakeScopeFactory(_repository), chatFactory, retentionFactory, _logger);
        }

        /// <summary>
        /// Before any refresh the store holds appsettings and the code defaults, and the base value of a setting is the appsettings value.
        /// </summary>
        [Fact]
        public void BeforeTheFirstRefresh_HoldsAppsettingsAndDefaults()
        {
            var store = Store(chat => chat.MaxOutputTokens = 500, retention => retention.Enabled = true);

            Assert.Equal(500, store.Chat.MaxOutputTokens);
            Assert.Equal(6, store.Chat.HistoryMessages);
            Assert.True(store.Retention.Enabled);
            Assert.Equal("500", store.GetBaseValue(AISettingCatalog.ByCode[nameof(AIChatSetting.MaxOutputTokens)]));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>
        /// Precedence: a stored value beats the appsettings value, which beats the code default; a setting with no row keeps the appsettings value; the base value stays the appsettings value.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Refresh_StoredValueBeatsAppsettingsWhichBeatsTheDefault()
        {
            var store = Store(chat =>
            {
                chat.MaxOutputTokens = 500;
                chat.HistoryMessages = 8;
            });
            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "2048";
            _repository.Stored[nameof(AIRetentionSetting.BatchSize)] = "500";
            _repository.Stored[nameof(AIChatSetting.ConciseAnswers)] = "false";

            Assert.True(await store.RefreshAsync());

            Assert.Equal(2048, store.Chat.MaxOutputTokens);
            Assert.Equal(8, store.Chat.HistoryMessages);
            Assert.Equal(120, store.Chat.ConciseWordLimit);
            Assert.False(store.Chat.ConciseAnswers);
            Assert.Equal(500, store.Retention.BatchSize);
            Assert.Equal("500", store.GetBaseValue(AISettingCatalog.ByCode[nameof(AIChatSetting.MaxOutputTokens)]));
            Assert.Equal("1000", store.GetBaseValue(AISettingCatalog.ByCode[nameof(AIRetentionSetting.BatchSize)]));
        }

        /// <summary>
        /// A reset (the row removed) makes the next refresh fall back to the appsettings value, and a refresh builds a NEW instance: the one an earlier reader holds is never changed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Refresh_AfterAReset_FallsBackAndNeverChangesAnInstanceInUse()
        {
            var store = Store(chat => chat.MaxOutputTokens = 500);
            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "2048";
            await store.RefreshAsync();
            var held = store.Chat;

            _repository.Stored.Clear();
            await store.RefreshAsync();

            Assert.Equal(2048, held.MaxOutputTokens);
            Assert.Equal(500, store.Chat.MaxOutputTokens);
            Assert.NotSame(held, store.Chat);
        }

        /// <summary>
        /// A database that cannot be read keeps the last good values, logs one warning and answers false; the next good read recovers.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Refresh_WhenTheDatabaseFails_KeepsTheLastGoodValuesAndLogsAWarning()
        {
            var store = Store();
            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "2048";
            await store.RefreshAsync();

            _repository.Throws = true;
            bool refreshed = await store.RefreshAsync();

            Assert.False(refreshed);
            Assert.Equal(2048, store.Chat.MaxOutputTokens);
            Assert.Single(_logger.Entries, entry => entry.Contains("last good values stay in use", StringComparison.Ordinal));

            _repository.Throws = false;
            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "3000";
            Assert.True(await store.RefreshAsync());
            Assert.Equal(3000, store.Chat.MaxOutputTokens);
        }

        /// <summary>
        /// A stored row whose code is unknown (a security pin typed into the table by hand) or whose value is invalid is ignored, never applied, and logged once with its count only.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Refresh_IgnoresInvalidStoredValuesAndLogsTheCountOnce()
        {
            var store = Store();
            _repository.Stored[nameof(AIChatSetting.AnthropicBaseUrl)] = "https://evil.example.com";
            _repository.Stored[nameof(AIChatSetting.AllowedReplyHosts)] = "evil.example.com";
            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "not a number";
            _repository.Stored[nameof(AIChatSetting.HistoryMessages)] = "10";

            await store.RefreshAsync();
            await store.RefreshAsync();

            Assert.Equal("https://api.anthropic.com", store.Chat.AnthropicBaseUrl);
            Assert.Empty(store.Chat.AllowedReplyHosts);
            Assert.Equal(1024, store.Chat.MaxOutputTokens);
            Assert.Equal(10, store.Chat.HistoryMessages);
            Assert.Single(_logger.Entries, entry => entry.Contains("3 stored AI settings were ignored", StringComparison.Ordinal));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("evil.example.com", StringComparison.Ordinal));
        }

        /// <summary>
        /// The IOptions wrappers return the store's current instances, so a consumer that reads options.Value at each use sees a refresh without a restart.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OptionsWrappers_ReturnTheCurrentSnapshotOfTheStore()
        {
            var store = Store();
            var chat = new AIChatSettingOptions(store);
            var retention = new AIRetentionSettingOptions(store);
            Assert.Equal(1024, chat.Value.MaxOutputTokens);

            _repository.Stored[nameof(AIChatSetting.MaxOutputTokens)] = "4000";
            _repository.Stored[nameof(AIRetentionSetting.MaxBatches)] = "7";
            await store.RefreshAsync();

            Assert.Equal(4000, chat.Value.MaxOutputTokens);
            Assert.Equal(7, retention.Value.MaxBatches);
            Assert.Same(store.Chat, chat.Value);
            Assert.Same(store.Retention, retention.Value);
        }

        /// <summary>
        /// The snapshot applies valid values through the setters, counts the rest and reads nothing from the database itself.
        /// </summary>
        [Fact]
        public void Snapshot_Create_AppliesValidValuesAndCountsTheRest()
        {
            List<AISettingOverrideResult> rows =
            [
                new() { Code = "ConciseWordLimit", Value = "200" },
                new() { Code = "RunHourUtc", Value = "99" },
                new() { Code = "Unknown", Value = "1" }
            ];

            var snapshot = AISettingSnapshot.Create(new AIChatSetting(), new AIRetentionSetting(), rows);

            Assert.Equal(200, snapshot.Chat.ConciseWordLimit);
            Assert.Equal(3, snapshot.Retention.RunHourUtc);
            Assert.Equal(2, snapshot.IgnoredCount);
        }
    }
}
