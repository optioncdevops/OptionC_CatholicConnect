namespace CatholicConnect.AIAssistant.Application.Models.AICustomerKey
{
    /// <summary>
    /// The owner of a stored API key: for a client key the account and provider it belongs to, for a platform key the provider and the identifier of the master key that encrypted it. The encryption service authenticates these values as
    /// associated data (AES-GCM AAD), so a cipher text copied from one row to another (another account or provider) no longer decrypts. The values are not secret and are never stored in the cipher text.
    /// </summary>
    public class AIKeyBinding
    {
        /// <summary>Gets or sets the AI account the key belongs to (AIAssistant.ApiCredential.AccountId).</summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the key is a PLATFORM key (the key OptionC buys, shared by customers). A platform key has no account, so its associated data is
        /// <c>platform|{ProviderId}|{MasterKeyId}</c> and <see cref="AccountId"/> is not part of it; a client key keeps <c>AIKey|{AccountId}|{ProviderId}|{MasterKeyId}</c> exactly as before.
        /// </summary>
        public bool IsPlatform { get; set; }

        /// <summary>Gets or sets the provider of the key (AIAssistant.ApiCredential.ProviderId).</summary>
        public int ProviderId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the master key that encrypted the stored value (AIAssistant.ApiCredential.MasterKeyId). Used when reading: it selects the master key (the current one, or
        /// a previous one from AIAssistantSecurity:PreviousKeys); empty means the current key. When saving, the service uses its own current identifier and ignores this value.
        /// </summary>
        public string? MasterKeyId { get; set; }
    }
}
