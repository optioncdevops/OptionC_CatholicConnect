namespace CatholicConnect.AIAssistant.Application.Contracts.AIProvider
{
    /// <summary>
    /// One provider wire format (design section 5): turns an AIAdapterRequest into the provider's HTTP call and the answer into text plus the four normalized token counts. An adapter is
    /// picked by the provider Kind stored in the database. It never logs the key or any chat text, calls only addresses that pass OutboundUrlPolicy (also after the host name is resolved)
    /// and maps every failure to AIAdapterError instead of throwing.
    /// </summary>
    public interface IAIProviderAdapter
    {
        /// <summary>
        /// Gets the provider kind this adapter serves: 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAICompatible (AIAssistant.Provider.Kind).
        /// </summary>
        int Kind { get; }

        /// <summary>
        /// Sends one request to the provider.
        /// </summary>
        /// <param name="request">The plain key, base URL, model, prompt blocks and turns.</param>
        /// <returns>The answer text and token counts, or the error.</returns>
        Task<AIAdapterResponse> SendAsync(AIAdapterRequest request);
    }

    /// <summary>
    /// Picks the adapter of a provider kind.
    /// </summary>
    public interface IAIProviderAdapterResolver
    {
        /// <summary>
        /// Finds the adapter of a provider kind.
        /// </summary>
        /// <param name="kind">The provider kind.</param>
        /// <returns>The adapter, or null when the service has no adapter registered for the kind.</returns>
        IAIProviderAdapter? Resolve(int kind);
    }

    /// <summary>
    /// Resolves a host name to its addresses, so the adapter can test every address before it connects. A separate contract so a test can answer without a network.
    /// </summary>
    public interface IAIHostResolver
    {
        /// <summary>
        /// Resolves a host name.
        /// </summary>
        /// <param name="host">The host name or address text.</param>
        /// <returns>Every address of the host; empty when it does not resolve.</returns>
        Task<IReadOnlyList<IPAddress>> ResolveAsync(string host);
    }

    /// <summary>
    /// Calls the model by key id: reads the key, decrypts it (a client key) or looks it up by name in the settings (a platform key), picks the adapter and calls it.
    /// </summary>
    public interface IAIModelCallService
    {
        /// <summary>
        /// Calls the provider of a key.
        /// </summary>
        /// <param name="request">The key id, the model code, the prompt blocks and the turns.</param>
        /// <returns>The adapter answer, or an error: KeyUnavailable (no key, not usable, not readable), NoAdapter, or what the adapter maps.</returns>
        Task<AIAdapterResponse> CallAsync(AIModelCallRequest request);
    }

    /// <summary>
    /// Reads the value of a platform key by the name stored in the database.
    /// </summary>
    public interface IAIPlatformKeyProvider
    {
        /// <summary>
        /// Gets a platform key value.
        /// </summary>
        /// <param name="keyRef">The name stored in AIAssistant.ApiCredential.KeyRef.</param>
        /// <returns>The key, or null when the settings hold no value under that name.</returns>
        string? GetKey(string keyRef);
    }
}
