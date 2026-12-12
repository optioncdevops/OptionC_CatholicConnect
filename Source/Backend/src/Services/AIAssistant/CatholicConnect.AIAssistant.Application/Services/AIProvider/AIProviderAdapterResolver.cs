namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// Picks the adapter of a provider kind from the adapters registered in the host. The host registers one adapter per provider kind: Anthropic (1), OpenAI (2), Gemini (3) and OpenAI compatible (4); a kind with no registered adapter answers "no adapter yet".
    /// </summary>
    public class AIProviderAdapterResolver(IEnumerable<IAIProviderAdapter> adapters): IAIProviderAdapterResolver
    {
        /// <summary>
        /// Finds the registered adapter of a provider kind.
        /// </summary>
        /// <param name="kind">The provider kind (AIAssistant.Provider.Kind).</param>
        /// <returns>The adapter, or null when none is registered for the kind.</returns>
        public IAIProviderAdapter? Resolve(int kind)
        {
            return adapters.FirstOrDefault(adapter => adapter.Kind == kind);
        }
    }
}
