namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for the small provider classes: the adapter resolver, the platform key provider, the DNS host resolver, the outbound connection guard and the settings of the chat.
    /// </summary>
    public class AIProviderSupportTests
    {
        /// <summary>
        /// The resolver returns the adapter of the kind and null for a kind that has none.
        /// </summary>
        [Fact]
        public void Resolver_PicksByKindAndAnswersNullForAKindWithoutAnAdapter()
        {
            var anthropic = new FakeAIProviderAdapter(AIProviderKind.Anthropic);
            var resolver = new AIProviderAdapterResolver([anthropic]);

            Assert.Same(anthropic, resolver.Resolve(AIProviderKind.Anthropic));
            Assert.Null(resolver.Resolve(AIProviderKind.OpenAI));
            Assert.Null(resolver.Resolve(AIProviderKind.Gemini));
            Assert.Null(resolver.Resolve(AIProviderKind.OpenAICompatible));
            Assert.Null(new AIProviderAdapterResolver([]).Resolve(AIProviderKind.Anthropic));
        }

        /// <summary>
        /// The platform key provider finds a value by name whatever its case, trims it and answers null for a missing or blank value.
        /// </summary>
        [Fact]
        public void PlatformKeyProvider_ReadsByNameAndIgnoresBlankValues()
        {
            var setting = new AIPlatformKeySetting { Keys = new Dictionary<string, string> { ["Main-Key"] = "  value-1  ", ["blank"] = "  " } };
            var provider = new AIPlatformKeyProvider(Options.Create(setting));

            Assert.Equal("value-1", provider.GetKey("main-key"));
            Assert.Equal("value-1", provider.GetKey(" MAIN-KEY "));
            Assert.Null(provider.GetKey("blank"));
            Assert.Null(provider.GetKey("unknown"));
            Assert.Throws<ArgumentException>(() => provider.GetKey(" "));
        }

        /// <summary>
        /// The platform key settings start empty and a null dictionary is replaced by an empty one.
        /// </summary>
        [Fact]
        public void PlatformKeySetting_DefaultsToNoKeys()
        {
            var setting = new AIPlatformKeySetting { Keys = null! };

            Assert.Empty(setting.Keys);
            Assert.Equal("AIPlatformKeys", AIPlatformKeySetting.SectionName);
        }

        /// <summary>
        /// The DNS resolver returns a literal address as it is and refuses a blank host.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task DnsHostResolver_LiteralAddress_IsReturnedAsItIs()
        {
            var addresses = await new DnsHostResolver().ResolveAsync("93.184.216.34");

            Assert.Equal([IPAddress.Parse("93.184.216.34")], addresses);
            await Assert.ThrowsAsync<ArgumentException>(() => new DnsHostResolver().ResolveAsync(" "));
        }

        /// <summary>
        /// The provider HttpClient handler never follows a redirect and has the connect guard installed.
        /// </summary>
        [Fact]
        public void OutboundConnection_Handler_HasNoRedirectsAndTheGuard()
        {
            using var handler = AIOutboundConnection.CreateHandler();

            Assert.False(handler.AllowAutoRedirect);
            Assert.NotNull(handler.ConnectCallback);
        }

        /// <summary>
        /// A real HttpClient on the guarded handler refuses a loopback, private and metadata address at connect time (an HttpRequestException) and never opens a socket to it.
        /// </summary>
        /// <param name="url">The URL the client is asked to call.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("http://127.0.0.1:9/")]
        [InlineData("http://10.0.0.7:9/")]
        [InlineData("http://192.168.1.1:9/")]
        [InlineData("http://169.254.169.254/latest/meta-data")]
        [InlineData("http://[::1]:9/")]
        public async Task OutboundConnection_NonPublicAddress_IsRefusedAtConnectTime(string url)
        {
            using var client = new HttpClient(AIOutboundConnection.CreateHandler()) { Timeout = TimeSpan.FromSeconds(10) };

            var failure = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri(url)));

            Assert.Contains(AIKeyTestMessages.UrlRefused, failure.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// The chat settings have their defaults and replace a value that is too small or blank by the default.
        /// </summary>
        [Fact]
        public void ChatSetting_DefaultsAndNormalisation()
        {
            var defaults = new AIChatSetting();
            var normalised = new AIChatSetting { MaxOutputTokens = 0, HistoryMessages = 1, ConversationMessages = -5, ConnectionTestMaxTokens = 0, TestMessageMaxTokens = 0, TruncatedAnswerRetryFactor = 0, TruncatedAnswerRetryMaxTokens = 0, RequestTimeoutSeconds = 0, MaxResponseBytes = 0, AnthropicBaseUrl = " ", AnthropicVersion = "" };

            Assert.Equal(1024, defaults.MaxOutputTokens);
            Assert.Equal(6, defaults.HistoryMessages);
            Assert.Equal(500, defaults.ConversationMessages);
            Assert.Equal(256, defaults.ConnectionTestMaxTokens);
            Assert.Equal(512, defaults.TestMessageMaxTokens);
            Assert.Equal(4, defaults.TruncatedAnswerRetryFactor);
            Assert.Equal(8192, defaults.TruncatedAnswerRetryMaxTokens);
            Assert.Equal(4, normalised.TruncatedAnswerRetryFactor);
            Assert.Equal(8192, normalised.TruncatedAnswerRetryMaxTokens);
            Assert.Equal(60, defaults.RequestTimeoutSeconds);
            Assert.Equal(1_000_000, defaults.MaxResponseBytes);
            Assert.Equal("https://api.anthropic.com", defaults.AnthropicBaseUrl);
            Assert.Equal("2023-06-01", defaults.AnthropicVersion);
            Assert.Equal(1024, normalised.MaxOutputTokens);
            Assert.Equal(6, normalised.HistoryMessages);
            Assert.Equal(500, normalised.ConversationMessages);
            Assert.Equal(256, normalised.ConnectionTestMaxTokens);
            Assert.Equal(512, normalised.TestMessageMaxTokens);
            Assert.Equal(60, normalised.RequestTimeoutSeconds);
            Assert.Equal(1_000_000, normalised.MaxResponseBytes);
            Assert.Equal("https://api.anthropic.com", normalised.AnthropicBaseUrl);
            Assert.Equal("2023-06-01", normalised.AnthropicVersion);
            Assert.Equal("AIChat", AIChatSetting.SectionName);
        }

        /// <summary>
        /// The chat settings bind from configuration, and the platform key values bind by name, so the values can come from user secrets or the environment.
        /// </summary>
        [Fact]
        public void Settings_BindFromConfiguration()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AIChat:MaxOutputTokens"] = "512",
                ["AIPlatformKeys:Keys:main"] = "secret-value-from-the-environment"
            }).Build();

            var chat = configuration.GetSection(AIChatSetting.SectionName).Get<AIChatSetting>()!;
            var keys = configuration.GetSection(AIPlatformKeySetting.SectionName).Get<AIPlatformKeySetting>()!;

            Assert.Equal(512, chat.MaxOutputTokens);
            Assert.Equal("secret-value-from-the-environment", keys.Keys["MAIN"]);
        }
    }
}
