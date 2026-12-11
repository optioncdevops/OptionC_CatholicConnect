namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// Reads the value of a platform key from the section AIPlatformKeys by the name stored in the database. The values come from user secrets or the environment, never from a committed file.
    /// </summary>
    public class AIPlatformKeyProvider(IOptions<AIPlatformKeySetting> options): IAIPlatformKeyProvider
    {
        /// <summary>
        /// Gets a platform key value by name (case does not matter).
        /// </summary>
        /// <param name="keyRef">The name stored in AIAssistant.ApiCredential.KeyRef.</param>
        /// <returns>The key, or null when the settings hold no value under that name.</returns>
        public string? GetKey(string keyRef)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(keyRef);
            return options.Value.Keys.TryGetValue(keyRef.Trim(), out string? key) && !string.IsNullOrWhiteSpace(key) ? key.Trim() : null;
        }
    }
}
