namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The settings that protect the client API keys (section AIAssistantSecurity). A client key is stored only as AES-256-GCM cipher text made with the master key below.
    /// The master key is a secret: it is NEVER committed and no appsettings file has this section at all. The service starts without it
    /// and only the action that saves a client key refuses ("The encryption key is not configured.") until a real value is supplied from user secrets or the environment:
    /// <c>dotnet user-secrets set "AIAssistantSecurity:MasterKey" "&lt;HashEncryption.GenerateKey()&gt;"</c> (from the API project folder), or the environment variable
    /// <c>AIAssistantSecurity__MasterKey</c>. Keep the same value in every instance of an environment: a key saved with one master key can only be read with that key.
    /// </summary>
    public class AIAssistantSecuritySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "AIAssistantSecurity";

        /// <summary>The length of the master key in bytes (AES-256).</summary>
        public const int MasterKeyByteLength = 32;

        /// <summary>
        /// Gets or sets the master key as Base64 text of 32 random bytes (create one with HashEncryption.GenerateKey()); empty or "&lt;set-locally&gt;" means not configured.
        /// </summary>
        public string MasterKey { get; set => field = (value ?? string.Empty).Trim(); } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the master key, stored with every key it encrypts so a later rotation knows which key to use (at most 50 characters; not a secret).
        /// </summary>
        public string MasterKeyId { get; set => field = (value ?? string.Empty).Trim(); } = "k1";

        /// <summary>
        /// Gets or sets the earlier master keys by their identifier (<c>AIAssistantSecurity:PreviousKeys:{id}</c>, Base64 of 32 bytes), so a key saved before a master key rotation can still be read: the
        /// stored MasterKeyId of a key selects its master key. Like the master key these are secrets: user secrets or the environment variable <c>AIAssistantSecurity__PreviousKeys__{id}</c> only, NEVER an
        /// appsettings file. Empty by default.
        /// </summary>
        public Dictionary<string, string> PreviousKeys { get; set => field = (value ?? []).ToDictionary(item => item.Key.Trim(), item => (item.Value ?? string.Empty).Trim(), StringComparer.Ordinal); } = new(StringComparer.Ordinal);

        /// <summary>
        /// Gets or sets a value indicating whether a stored key made before the owner binding existed (no associated data) is still read. True by default so existing rows keep working; set it to
        /// false once every key has been saved again, so a cipher text copied between rows can never be read.
        /// </summary>
        public bool AllowUnboundKeys { get; set; } = true;
    }
}
