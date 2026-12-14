namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="AIModelCallService"/>: it reads the key row, decrypts a client key with the master key or looks a platform key up by name, picks the adapter by the provider kind from
    /// the database, passes the model from the database to it and never logs the key.
    /// </summary>
    public class AIModelCallServiceTests
    {
        private const string PlainKey = "sk-ant-test-0123456789abcdefghijkl";

        private readonly FakeAIModelCallRepository _repository = new();
        private readonly FakePlatformKeys _platformKeys = new();
        private readonly FakeAIProviderAdapter _adapter = new(AIProviderKind.Anthropic);
        private readonly CapturingLogger<AIModelCallService> _logger = new();
        private readonly IOptions<AIAssistantSecuritySetting> _security = TestSecurity.Configured();
        private readonly DateTimeOffset _now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

        private AIModelCallService Service(IOptions<AIAssistantSecuritySetting>? security = null, params IAIProviderAdapter[] adapters)
        {
            var all = adapters.Length == 0 ? adapters.Append(_adapter).ToArray() : adapters;
            return new AIModelCallService(_repository, new AIKeyEncryptionService(security ?? _security), _platformKeys, new AIProviderAdapterResolver(all), new FixedTimeProvider(_now), _logger);
        }

        private AIModelCallRequest Request(bool ignoreStatus = false)
        {
            return new AIModelCallRequest
            {
                CredentialId = 9,
                ModelCode = "model-from-the-database",
                MaxOutputTokens = 300,
                IgnoreKeyStatus = ignoreStatus,
                SystemBlocks = [new AIPromptBlock { Text = "rules", CacheBreakpoint = true }],
                Turns = [new AIChatTurn { Role = AIChatLimits.UserRole, Text = "question" }]
            };
        }

        private void UseClientKey()
        {
            _repository.Key = ChatTestData.ClientKey(new AIKeyEncryptionService(_security).Encrypt(PlainKey, ChatTestData.Binding()));
        }

        /// <summary>
        /// A client key is decrypted with the master key and the plain key, base URL, model, token limit, blocks and turns reach the adapter; the answer comes back as it is.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_ClientKey_DecryptsAndCallsTheAdapter()
        {
            UseClientKey();
            _repository.Key!.BaseUrl = "https://proxy.example.org";

            var response = await Service().CallAsync(Request());

            Assert.True(response.Succeeded);
            var sent = Assert.Single(_adapter.Requests);
            Assert.Equal(PlainKey, sent.ApiKey);
            Assert.Equal("https://proxy.example.org", sent.BaseUrl);
            Assert.Equal("model-from-the-database", sent.ModelCode);
            Assert.Equal(300, sent.MaxOutputTokens);
            Assert.Single(sent.SystemBlocks);
            Assert.Single(sent.Turns);
        }

        /// <summary>
        /// A platform key is looked up by the name stored in the database.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_PlatformKey_IsReadByItsName()
        {
            _repository.Key = new AIChatKeyUseResult { Id = 2, ProviderKind = AIProviderKind.Anthropic, Source = AIKeyStatus.PlatformSource, KeyRef = "main-key", Status = AIKeyStatus.Active };
            _platformKeys.Values["main-key"] = PlainKey;

            var response = await Service().CallAsync(Request());

            Assert.True(response.Succeeded);
            Assert.Equal(PlainKey, _adapter.Requests[0].ApiKey);
        }

        /// <summary>
        /// A platform key with no value in the settings, no name, or no cipher text on a client key gives KeyUnavailable and no adapter call.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_NoKeyValue_IsKeyUnavailable()
        {
            _repository.Key = new AIChatKeyUseResult { Id = 2, ProviderKind = AIProviderKind.Anthropic, Source = AIKeyStatus.PlatformSource, KeyRef = "missing", Status = AIKeyStatus.Active };
            var noValue = await Service().CallAsync(Request());
            _repository.Key = new AIChatKeyUseResult { Id = 2, ProviderKind = AIProviderKind.Anthropic, Source = AIKeyStatus.PlatformSource, KeyRef = null, Status = AIKeyStatus.Active };
            var noName = await Service().CallAsync(Request());
            _repository.Key = ChatTestData.ClientKey([]);
            var noCipher = await Service().CallAsync(Request());

            Assert.Equal(AIAdapterError.KeyUnavailable, noValue.Error);
            Assert.Equal(AIAdapterError.KeyUnavailable, noName.Error);
            Assert.Equal(AIAdapterError.KeyUnavailable, noCipher.Error);
            Assert.Empty(_adapter.Requests);
        }

        /// <summary>
        /// A cipher text made with another master key, a damaged cipher text and a missing master key all give KeyUnavailable (never an exception) and no adapter call.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_UnreadableCipher_IsKeyUnavailable()
        {
            _repository.Key = ChatTestData.ClientKey(new AIKeyEncryptionService(TestSecurity.Configured()).Encrypt(PlainKey, ChatTestData.Binding()));
            var otherMaster = await Service().CallAsync(Request());
            _repository.Key = ChatTestData.ClientKey([1, 2, 3, 4]);
            var damaged = await Service().CallAsync(Request());
            UseClientKey();
            var noMaster = await Service(TestSecurity.With(string.Empty)).CallAsync(Request());

            Assert.Equal(AIAdapterError.KeyUnavailable, otherMaster.Error);
            Assert.Equal(AIAdapterError.KeyUnavailable, damaged.Error);
            Assert.Equal(AIAdapterError.KeyUnavailable, noMaster.Error);
            Assert.Empty(_adapter.Requests);
        }

        /// <summary>
        /// No such key, a Disabled or Invalid key and an expired key are refused when the status counts, and a staff connection test may call a key that is not Active.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_KeyStatus_IsCheckedUnlessIgnored()
        {
            UseClientKey();
            _repository.Key!.Status = AIKeyStatus.Disabled;
            var disabled = await Service().CallAsync(Request());
            _repository.Key.Status = AIKeyStatus.Invalid;
            var invalid = await Service().CallAsync(Request());
            _repository.Key.Status = AIKeyStatus.Active;
            _repository.Key.ExpiresOn = _now.UtcDateTime.AddMinutes(-1);
            var expired = await Service().CallAsync(Request());
            _repository.Key.ExpiresOn = _now.UtcDateTime.AddMinutes(1);
            var notYetExpired = await Service().CallAsync(Request());
            _repository.Key.Status = AIKeyStatus.Invalid;
            var staffTest = await Service().CallAsync(Request(ignoreStatus: true));
            _repository.Key = null;
            var missing = await Service().CallAsync(Request());

            Assert.Equal(AIAdapterError.KeyUnavailable, disabled.Error);
            Assert.Equal(AIAdapterError.KeyUnavailable, invalid.Error);
            Assert.Equal(AIAdapterError.KeyUnavailable, expired.Error);
            Assert.True(notYetExpired.Succeeded);
            Assert.True(staffTest.Succeeded);
            Assert.Equal(AIAdapterError.KeyUnavailable, missing.Error);
            Assert.Equal(2, _adapter.Requests.Count);
        }

        /// <summary>
        /// A provider kind with no adapter (OpenAI, Gemini, OpenAI-compatible) answers NoAdapter, and the adapter of another kind is not used.
        /// </summary>
        /// <param name="kind">The provider kind of the key.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIProviderKind.OpenAI)]
        [InlineData(AIProviderKind.Gemini)]
        [InlineData(AIProviderKind.OpenAICompatible)]
        [InlineData(99)]
        public async Task CallAsync_KindWithoutAnAdapter_IsNoAdapter(int kind)
        {
            UseClientKey();
            _repository.Key!.ProviderKind = kind;

            var response = await Service().CallAsync(Request());

            Assert.False(response.Succeeded);
            Assert.Equal(AIAdapterError.NoAdapter, response.Error);
            Assert.Empty(_adapter.Requests);
        }

        /// <summary>
        /// The adapter is picked by the provider kind of the key from the database: a registered adapter for kind 4 serves a kind 4 key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_RegisteredAdapterOfAnotherKind_IsPickedByKind()
        {
            var compatible = new FakeAIProviderAdapter(AIProviderKind.OpenAICompatible);
            UseClientKey();
            _repository.Key!.ProviderKind = AIProviderKind.OpenAICompatible;

            var response = await Service(null, _adapter, compatible).CallAsync(Request());

            Assert.True(response.Succeeded);
            Assert.Single(compatible.Requests);
            Assert.Empty(_adapter.Requests);
        }

        /// <summary>
        /// An adapter error is returned as it is.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_AdapterFails_ReturnsItsError()
        {
            UseClientKey();
            _adapter.Response = ChatTestData.Failure(AIAdapterError.RateLimited);

            var response = await Service().CallAsync(Request());

            Assert.Equal(AIAdapterError.RateLimited, response.Error);
        }

        /// <summary>
        /// The key is never logged, whatever fails.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_EveryOutcome_NeverLogsTheKey()
        {
            UseClientKey();
            await Service().CallAsync(Request());
            _repository.Key!.Status = AIKeyStatus.Disabled;
            await Service().CallAsync(Request());
            _repository.Key = null;
            await Service().CallAsync(Request());
            _repository.Key = ChatTestData.ClientKey([1, 2, 3, 4]);
            await Service().CallAsync(Request());

            Assert.NotEmpty(_logger.Entries);
            Assert.All(_logger.Entries, message => Assert.DoesNotContain(PlainKey, message, StringComparison.Ordinal));
        }

        /// <summary>
        /// A null request is refused with an exception.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_NullRequest_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().CallAsync(null!));
        }
        /// <summary>
        /// A platform key kept as cipher text (no settings entry name) is decrypted with the master key and the PLATFORM binding (its provider and master key id) and the plain key reaches the adapter; a platform key
        /// with a settings entry name keeps being read by name, even when it has no cipher text (the old route).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_PlatformKeyWithCipherText_IsDecryptedWithThePlatformBinding()
        {
            var encryption = new AIKeyEncryptionService(_security);
            _repository.Key = new AIChatKeyUseResult
            {
                Id = 2,
                AccountId = null,
                ProviderId = 1,
                ProviderKind = AIProviderKind.Anthropic,
                Source = AIKeyStatus.PlatformSource,
                KeyRef = null,
                CipherText = encryption.Encrypt(PlainKey, new AIKeyBinding { ProviderId = 1, IsPlatform = true }),
                MasterKeyId = TestSecurity.MasterKeyId,
                Status = AIKeyStatus.Active
            };

            var cipherResponse = await Service().CallAsync(Request());
            _repository.Key = new AIChatKeyUseResult { Id = 2, ProviderKind = AIProviderKind.Anthropic, Source = AIKeyStatus.PlatformSource, KeyRef = "main-key", Status = AIKeyStatus.Active };
            _platformKeys.Values["main-key"] = "settings-value-key-123456";
            var refResponse = await Service().CallAsync(Request());

            Assert.True(cipherResponse.Succeeded);
            Assert.True(refResponse.Succeeded);
            Assert.Equal([PlainKey, "settings-value-key-123456"], _adapter.Requests.Select(request => request.ApiKey));
        }

        /// <summary>
        /// A platform cipher text that does not belong to its provider (copied to a row of another provider), or one made for a client key, is not readable: the call fails as KeyUnavailable, no adapter is called and the
        /// key is not logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task CallAsync_PlatformCipherForAnotherProvider_IsKeyUnavailable()
        {
            var encryption = new AIKeyEncryptionService(_security);
            _repository.Key = new AIChatKeyUseResult
            {
                Id = 2,
                ProviderId = 2,
                ProviderKind = AIProviderKind.Anthropic,
                Source = AIKeyStatus.PlatformSource,
                CipherText = encryption.Encrypt(PlainKey, new AIKeyBinding { ProviderId = 1, IsPlatform = true }),
                MasterKeyId = TestSecurity.MasterKeyId,
                Status = AIKeyStatus.Active
            };

            var response = await Service().CallAsync(Request());

            Assert.Equal(AIAdapterError.KeyUnavailable, response.Error);
            Assert.Empty(_adapter.Requests);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
        }
    }
}
