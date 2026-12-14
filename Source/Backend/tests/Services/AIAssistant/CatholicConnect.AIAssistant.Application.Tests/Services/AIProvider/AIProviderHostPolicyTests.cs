namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="AIProviderHostPolicy"/>: the code default host of each public kind, the hosts the settings add, the host of the Anthropic base URL setting, the kind that is not pinned and
    /// the refusal of everything else (a look-alike host, a host of another kind, a text that is not a URL, an unknown kind).
    /// </summary>
    public class AIProviderHostPolicyTests
    {
        private static AIProviderHostPolicy Policy(AIChatSetting? setting = null)
        {
            return new AIProviderHostPolicy(Options.Create(setting ?? new AIChatSetting()));
        }

        /// <summary>
        /// A table of the default pin: the official host of each public kind passes (also with a path, a port, another case or a trailing dot), every other host fails, a blank URL passes.
        /// </summary>
        /// <param name="kind">The provider kind.</param>
        /// <param name="url">The base URL.</param>
        /// <param name="expected">Whether the URL is allowed.</param>
        [Theory]
        [InlineData(AIProviderKind.Anthropic, "https://api.anthropic.com", true)]
        [InlineData(AIProviderKind.Anthropic, "https://API.ANTHROPIC.COM/v1/", true)]
        [InlineData(AIProviderKind.Anthropic, "https://api.anthropic.com:443", true)]
        [InlineData(AIProviderKind.Anthropic, "https://api.anthropic.com./v1", true)]
        [InlineData(AIProviderKind.Anthropic, "  https://api.anthropic.com  ", true)]
        [InlineData(AIProviderKind.Anthropic, null, true)]
        [InlineData(AIProviderKind.Anthropic, "", true)]
        [InlineData(AIProviderKind.Anthropic, "   ", true)]
        [InlineData(AIProviderKind.Anthropic, "https://api.anthropic.com.evil.example.org", false)]
        [InlineData(AIProviderKind.Anthropic, "https://evil-api.anthropic.com", false)]
        [InlineData(AIProviderKind.Anthropic, "https://anthropic.com", false)]
        [InlineData(AIProviderKind.Anthropic, "https://api.openai.com", false)]
        [InlineData(AIProviderKind.Anthropic, "https://93.184.216.34", false)]
        [InlineData(AIProviderKind.Anthropic, "https://evil.example.org/api.anthropic.com", false)]
        [InlineData(AIProviderKind.Anthropic, "https://api.anthropic.com@evil.example.org", false)]
        [InlineData(AIProviderKind.Anthropic, "not a url", false)]
        [InlineData(AIProviderKind.OpenAI, "https://api.openai.com/v1", true)]
        [InlineData(AIProviderKind.OpenAI, "https://api.anthropic.com", false)]
        [InlineData(AIProviderKind.Gemini, "https://generativelanguage.googleapis.com/v1beta", true)]
        [InlineData(AIProviderKind.Gemini, "https://api.openai.com", false)]
        [InlineData(AIProviderKind.OpenAICompatible, "http://localhost:11434", true)]
        [InlineData(AIProviderKind.OpenAICompatible, "https://models.example.com", true)]
        [InlineData(AIProviderKind.OpenAICompatible, null, true)]
        [InlineData(99, "https://api.anthropic.com", false)]
        [InlineData(0, "https://api.anthropic.com", false)]
        public void IsAllowed_DefaultPin_FollowsTheKind(int kind, string? url, bool expected)
        {
            Assert.Equal(expected, Policy().IsAllowed(kind, url));
        }

        /// <summary>
        /// A host added in AIChat:AllowedProviderHosts is allowed for its kind only (compared ignoring case), and the default host stays allowed.
        /// </summary>
        [Fact]
        public void IsAllowed_HostsOfTheSettings_AreAddedForTheirKindOnly()
        {
            var policy = Policy(new AIChatSetting { AllowedProviderHosts = new() { ["anthropic"] = [" Proxy.Example.org ", ""], ["OpenAI"] = ["openai-proxy.example.org"] } });

            Assert.True(policy.IsAllowed(AIProviderKind.Anthropic, "https://proxy.example.org/anthropic"));
            Assert.True(policy.IsAllowed(AIProviderKind.Anthropic, "https://api.anthropic.com"));
            Assert.False(policy.IsAllowed(AIProviderKind.Anthropic, "https://openai-proxy.example.org"));
            Assert.True(policy.IsAllowed(AIProviderKind.OpenAI, "https://openai-proxy.example.org"));
            Assert.False(policy.IsAllowed(AIProviderKind.Gemini, "https://proxy.example.org"));
        }

        /// <summary>
        /// The host of the AnthropicBaseUrl setting (a setting, never the database) is allowed for Anthropic.
        /// </summary>
        [Fact]
        public void IsAllowed_HostOfTheAnthropicBaseUrlSetting_IsAllowedForAnthropic()
        {
            var policy = Policy(new AIChatSetting { AnthropicBaseUrl = "https://gateway.example.org/anthropic" });

            Assert.True(policy.IsAllowed(AIProviderKind.Anthropic, "https://gateway.example.org/anthropic"));
            Assert.False(policy.IsAllowed(AIProviderKind.OpenAI, "https://gateway.example.org"));
        }

        /// <summary>
        /// The settings have no extra host by default, and the reply hosts, the limits and the default endpoint have their documented defaults.
        /// </summary>
        [Fact]
        public void Setting_Defaults_AreTheDocumentedOnes()
        {
            var setting = new AIChatSetting();

            Assert.Empty(setting.AllowedProviderHosts);
            Assert.Empty(setting.AllowedReplyHosts);
            Assert.Equal(1, setting.MaxConcurrentSendsPerUser);
            Assert.Equal(20, setting.SendsPerMinutePerUser);
            Assert.Equal(10, setting.ConversationStartsPerMinutePerUser);
            Assert.Equal("api.anthropic.com", AIProviderHostPolicy.AnthropicHost);
        }

        /// <summary>
        /// The limits fall back to their defaults for a value below one, and a reply host is trimmed and lower-cased.
        /// </summary>
        [Fact]
        public void Setting_InvalidLimitsAndMessyHosts_AreNormalised()
        {
            var setting = new AIChatSetting { MaxConcurrentSendsPerUser = 0, SendsPerMinutePerUser = -5, ConversationStartsPerMinutePerUser = 0, AllowedReplyHosts = [" Docs.Example.org. ", "", "docs.example.org"] };

            Assert.Equal(1, setting.MaxConcurrentSendsPerUser);
            Assert.Equal(20, setting.SendsPerMinutePerUser);
            Assert.Equal(10, setting.ConversationStartsPerMinutePerUser);
            Assert.Equal(["docs.example.org"], setting.AllowedReplyHosts);
        }
    }
}
