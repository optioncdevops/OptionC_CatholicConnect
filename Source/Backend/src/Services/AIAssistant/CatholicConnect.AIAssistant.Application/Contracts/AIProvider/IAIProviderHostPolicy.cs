namespace CatholicConnect.AIAssistant.Application.Contracts.AIProvider
{
    /// <summary>
    /// Pins each provider kind to the hosts it may call, so a provider base URL changed by staff (or in the database) cannot send a stored API key to a host of someone else. The pin is a
    /// code default per kind plus the hosts of the AIChat:AllowedProviderHosts setting; it is never read from the database. The same check runs when staff save a provider and in the adapter before
    /// every call (fail closed: a refused URL means no request is made and no key is sent).
    /// </summary>
    public interface IAIProviderHostPolicy
    {
        /// <summary>
        /// Says whether a provider of a kind may call a base URL.
        /// </summary>
        /// <param name="kind">The provider kind (AIAssistant.Provider.Kind).</param>
        /// <param name="baseUrl">The base URL; null or blank means the public endpoint of the kind, which is always acceptable.</param>
        /// <returns>True when the host of the URL is pinned for the kind, or the kind is the OpenAI compatible kind (not pinned); false for any other host, an address that is not a URL, or a kind the service does not know.</returns>
        bool IsAllowed(int kind, string? baseUrl);
    }
}
