namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// Implementation of IAIProviderHostPolicy: the official host of each public provider kind (a code default) plus the hosts of AIChat:AllowedProviderHosts for that kind, and for Anthropic the
    /// host of AIChat:AnthropicBaseUrl (also a setting). The host is compared by name, ignoring case and a trailing dot; the port and path are not part of the pin. The OpenAI compatible kind is not
    /// pinned (it is the one kind that may be a local server, judged by OutboundUrlPolicy). Nothing here reads the database.
    /// </summary>
    public class AIProviderHostPolicy(IOptions<AIChatSetting> options): IAIProviderHostPolicy
    {
        /// <summary>The official host of Anthropic.</summary>
        public const string AnthropicHost = "api.anthropic.com";

        /// <summary>The official host of OpenAI.</summary>
        public const string OpenAIHost = "api.openai.com";

        /// <summary>The official host of Google Gemini.</summary>
        public const string GeminiHost = "generativelanguage.googleapis.com";

        /// <summary>The name of the Anthropic kind in AIChat:AllowedProviderHosts.</summary>
        public const string AnthropicKindName = "Anthropic";

        /// <summary>The name of the OpenAI kind in AIChat:AllowedProviderHosts.</summary>
        public const string OpenAIKindName = "OpenAI";

        /// <summary>The name of the Gemini kind in AIChat:AllowedProviderHosts.</summary>
        public const string GeminiKindName = "Gemini";

        /// <summary>
        /// Says whether a provider of a kind may call a base URL.
        /// </summary>
        /// <param name="kind">The provider kind (AIAssistant.Provider.Kind).</param>
        /// <param name="baseUrl">The base URL; null or blank means the public endpoint of the kind, which is always acceptable.</param>
        /// <returns>True when the kind is the OpenAI compatible kind, the URL is blank, or its host is the official host of the kind or one the settings add; false otherwise.</returns>
        public bool IsAllowed(int kind, string? baseUrl)
        {
            if (kind == AIProviderKind.OpenAICompatible || string.IsNullOrWhiteSpace(baseUrl))
            {
                return true;
            }

            if (!Uri.TryCreate(baseUrl.Trim(), UriKind.Absolute, out var uri))
            {
                return false;
            }

            var setting = options.Value;
            string host = uri.DnsSafeHost.TrimEnd('.').ToLowerInvariant();
            (string name, string official) = kind switch
            {
                AIProviderKind.Anthropic => (AnthropicKindName, AnthropicHost),
                AIProviderKind.OpenAI => (OpenAIKindName, OpenAIHost),
                AIProviderKind.Gemini => (GeminiKindName, GeminiHost),
                _ => (string.Empty, string.Empty)
            };
            if (name.Length == 0)
            {
                return false;
            }

            bool configuredEndpoint = kind == AIProviderKind.Anthropic && Uri.TryCreate(setting.AnthropicBaseUrl, UriKind.Absolute, out var endpoint) && string.Equals(host, endpoint.DnsSafeHost.TrimEnd('.'), StringComparison.OrdinalIgnoreCase);
            bool added = setting.AllowedProviderHosts.TryGetValue(name, out string[]? hosts) && hosts.Contains(host);
            return host == official || configuredEndpoint || added;
        }
    }
}
