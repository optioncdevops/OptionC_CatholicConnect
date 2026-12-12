namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for the provider adapter registrations of the host (owner decision 2026-12-08: any API-key provider): the host gives the resolver one adapter for each of the four provider kinds, so no provider
    /// answers "no adapter yet".
    /// </summary>
    public class AIProviderAdapterRegistrationTests
    {
        /// <summary>
        /// The registrations of AddDIServicesSetup build an adapter for Anthropic (1), OpenAI (2), Gemini (3) and OpenAI compatible (4), and the resolver finds each by its kind.
        /// </summary>
        [Fact]
        public void AddDIServicesSetup_RegistersOneAdapterPerProviderKind()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath() }).Build();
            using var provider = new ServiceCollection().AddLogging().AddDIServicesSetup(configuration).BuildServiceProvider();

            var resolver = provider.GetRequiredService<CatholicConnect.AIAssistant.Application.Contracts.AIProvider.IAIProviderAdapterResolver>();
            List<CatholicConnect.AIAssistant.Application.Contracts.AIProvider.IAIProviderAdapter> adapters = [.. provider.GetServices<CatholicConnect.AIAssistant.Application.Contracts.AIProvider.IAIProviderAdapter>()];

            Assert.Equal([1, 2, 3, 4], adapters.Select(adapter => adapter.Kind).Order());
            int[] kinds = [1, 2, 3, 4];
            Assert.All(kinds, kind => Assert.Equal(kind, resolver.Resolve(kind)!.Kind));
            Assert.Null(resolver.Resolve(5));
        }
    }
}