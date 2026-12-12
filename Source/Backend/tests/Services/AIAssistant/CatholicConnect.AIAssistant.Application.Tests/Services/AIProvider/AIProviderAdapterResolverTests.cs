namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIProvider
{
    /// <summary>
    /// Tests for <see cref="AIProviderAdapterResolver"/> with the adapters the host registers (owner decision 2026-12-08: any provider): one adapter per kind, OpenAI (2) and OpenAI compatible (4) served by the
    /// same class with its own kind, and the shared transport helpers of the adapters.
    /// </summary>
    public sealed class AIProviderAdapterResolverTests: IDisposable
    {
        private readonly StubHttpMessageHandler _handler = new();
        private readonly CapturingLogger<OpenAIChatAdapter> _openAILogger = new();

        /// <summary>
        /// Disposes the stub handler.
        /// </summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        private AIProviderAdapterResolver Resolver()
        {
            var setting = new AIChatSetting();
            var options = Options.Create(setting);
            var factory = new StubHttpClientFactory(_handler);
            var resolver = new FakeHostResolver();
            var policy = new AIProviderHostPolicy(options);
            IAIProviderAdapter[] adapters =
            [
                new AnthropicAdapter(factory, resolver, policy, options, new CapturingLogger<AnthropicAdapter>()),
                new OpenAIChatAdapter(AIProviderKind.OpenAI, factory, resolver, policy, options, _openAILogger),
                new GeminiAdapter(factory, resolver, policy, options, new CapturingLogger<GeminiAdapter>()),
                new OpenAIChatAdapter(AIProviderKind.OpenAICompatible, factory, resolver, policy, options, _openAILogger)
            ];
            return new AIProviderAdapterResolver(adapters);
        }

        /// <summary>
        /// Each of the four provider kinds resolves to an adapter that serves exactly that kind; an unknown kind has none.
        /// </summary>
        /// <param name="kind">The provider kind.</param>
        /// <param name="expectedType">The adapter class that serves it.</param>
        [Theory]
        [InlineData(AIProviderKind.Anthropic, typeof(AnthropicAdapter))]
        [InlineData(AIProviderKind.OpenAI, typeof(OpenAIChatAdapter))]
        [InlineData(AIProviderKind.Gemini, typeof(GeminiAdapter))]
        [InlineData(AIProviderKind.OpenAICompatible, typeof(OpenAIChatAdapter))]
        public void Resolve_EveryKindHasItsAdapter(int kind, Type expectedType)
        {
            var adapter = Resolver().Resolve(kind);

            Assert.NotNull(adapter);
            Assert.IsType(expectedType, adapter);
            Assert.Equal(kind, adapter.Kind);
            Assert.Null(Resolver().Resolve(0));
            Assert.Null(Resolver().Resolve(5));
        }

        /// <summary>
        /// The status mapping shared by the adapters: 401 AuthFailed, 403 Forbidden, 429 RateLimited, 5xx Unavailable, other 4xx BadRequest, anything else Other.
        /// </summary>
        /// <param name="status">The HTTP status.</param>
        /// <param name="expected">The adapter error.</param>
        [Theory]
        [InlineData(401, AIAdapterError.AuthFailed)]
        [InlineData(403, AIAdapterError.Forbidden)]
        [InlineData(429, AIAdapterError.RateLimited)]
        [InlineData(500, AIAdapterError.Unavailable)]
        [InlineData(529, AIAdapterError.Unavailable)]
        [InlineData(400, AIAdapterError.BadRequest)]
        [InlineData(404, AIAdapterError.BadRequest)]
        [InlineData(422, AIAdapterError.BadRequest)]
        [InlineData(302, AIAdapterError.Other)]
        [InlineData(0, AIAdapterError.Other)]
        public void MapStatus_MapsEveryClass(int status, AIAdapterError expected)
        {
            Assert.Equal(expected, AIAdapterTransport.MapStatus(status));
        }

        /// <summary>
        /// The key-problem test of an error text: it names the API key in any case, and nothing else does.
        /// </summary>
        /// <param name="text">The error text.</param>
        /// <param name="expected">Whether it counts as a wrong key.</param>
        [Theory]
        [InlineData("Incorrect API key provided", true)]
        [InlineData("INVALID API KEY", true)]
        [InlineData("API key not valid", true)]
        [InlineData("max_tokens is too large", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void IsApiKeyProblem_ComparesWithoutRegardToCase(string? text, bool expected)
        {
            Assert.Equal(expected, AIAdapterTransport.IsApiKeyProblem(text));
        }
    }
}