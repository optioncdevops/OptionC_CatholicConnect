namespace CatholicConnect.AIAssistant.Application.Contracts.AICustomerKey
{
    /// <summary>
    /// Encrypts the client API keys with the master key of the AIAssistantSecurity settings (AES-256-GCM, a new random nonce per key) and binds each cipher text to its owner (account, provider and
    /// master key identifier) as associated data. A key stored before the binding existed is still read (unless AIAssistantSecurity:AllowUnboundKeys is false). A key made with an earlier master key
    /// is read with that key when the environment supplies it as AIAssistantSecurity:PreviousKeys:{id}. The master key is never returned, logged or put in an exception message.
    /// </summary>
    public interface IAIKeyEncryptionService
    {
        /// <summary>
        /// Gets a value indicating whether the master key setting holds a valid 256-bit Base64 key and a usable master key identifier.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Gets the identifier of the current master key, stored with every key it encrypts so a later rotation knows which key to use.
        /// </summary>
        string MasterKeyId { get; }

        /// <summary>
        /// Encrypts a plain API key with the current master key and binds it to its owner.
        /// </summary>
        /// <param name="plainKey">The plain API key; it is never kept.</param>
        /// <param name="binding">The account and provider the key will belong to.</param>
        /// <returns>The raw bytes of nonce, authentication tag and cipher text, to store in a binary column.</returns>
        /// <exception cref="InvalidOperationException">The master key is not configured; the message holds no key.</exception>
        byte[] Encrypt(string plainKey, AIKeyBinding binding);

        /// <summary>
        /// Decrypts a stored client key for one provider call. The plain key lives only for the call: never log it, store it or return it.
        /// </summary>
        /// <param name="cipherBytes">The raw bytes of nonce, authentication tag and cipher text read from the database.</param>
        /// <param name="binding">The account, provider and master key identifier stored with the key.</param>
        /// <returns>The plain API key.</returns>
        /// <exception cref="InvalidOperationException">The master key is not configured, or the stored master key identifier is neither the current one nor a supplied previous one; the message holds no key.</exception>
        /// <exception cref="CryptographicException">The value was changed, was made for another owner or another master key, or is a value without binding while AllowUnboundKeys is false.</exception>
        string Decrypt(byte[] cipherBytes, AIKeyBinding binding);
    }
}
