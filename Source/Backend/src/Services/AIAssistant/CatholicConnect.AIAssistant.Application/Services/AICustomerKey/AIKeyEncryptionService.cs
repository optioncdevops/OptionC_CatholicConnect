namespace CatholicConnect.AIAssistant.Application.Services.AICustomerKey
{
    /// <summary>
    /// Implementation of IAIKeyEncryptionService with HashEncryption.Encrypt (AES-256-GCM) and the master key of AIAssistantSecuritySetting. A missing or malformed master key does
    /// not stop the host: IsConfigured is false and Encrypt refuses with a message that names no key. Each cipher text is bound to its owner (AAD: account, provider, master key identifier for a client key; the word platform, the provider and the master key identifier for a platform key); the master
    /// key of a stored key is chosen by its stored identifier (the current key, or AIAssistantSecurity:PreviousKeys:{id} from user secrets or the environment); a value made before the binding
    /// existed is still read while AllowUnboundKeys is true.
    /// </summary>
    public class AIKeyEncryptionService(IOptions<AIAssistantSecuritySetting> options): IAIKeyEncryptionService
    {
        /// <summary>The text that starts the associated data of every bound key, so the data of a key can never equal the data of another kind of value.</summary>
        public const string AssociatedDataPrefix = "AIKey";

        /// <summary>The text that starts the associated data of every bound PLATFORM key (<c>platform|{ProviderId}|{MasterKeyId}</c>), so a platform cipher text can never be read as a client key or the other way round.</summary>
        public const string PlatformAssociatedDataPrefix = "platform";

        /// <summary>
        /// Gets a value indicating whether the master key is Base64 text of exactly 32 bytes (the placeholder "&lt;set-locally&gt;" is not) and the master key identifier is not empty and fits its column.
        /// </summary>
        public bool IsConfigured
        {
            get
            {
                var setting = options.Value;
                Span<byte> buffer = stackalloc byte[AIAssistantSecuritySetting.MasterKeyByteLength];
                return setting.MasterKey.Length > 0
                    && Convert.TryFromBase64String(setting.MasterKey, buffer, out int written)
                    && written == AIAssistantSecuritySetting.MasterKeyByteLength
                    && setting.MasterKeyId.Length is > 0 and <= AICustomerApiKeyLimits.MasterKeyIdMaxLength;
            }
        }

        /// <summary>
        /// Gets the identifier of the master key from the settings.
        /// </summary>
        public string MasterKeyId => options.Value.MasterKeyId;

        /// <summary>
        /// Encrypts a plain API key with the current master key: HashEncryption.Encrypt (a new random nonce each time) with the owner binding as associated data (the account, the provider and the
        /// current master key identifier), then the URL-safe Base64 result as raw bytes through ConversionHelper.ToCipherBytes. The cipher text only decrypts for the same owner.
        /// </summary>
        /// <param name="plainKey">The plain API key; it is never kept.</param>
        /// <param name="binding">The account and provider the key will belong to.</param>
        /// <returns>The raw bytes of nonce, authentication tag and cipher text.</returns>
        /// <exception cref="InvalidOperationException">The master key is not configured; the message holds no key.</exception>
        public byte[] Encrypt(string plainKey, AIKeyBinding binding)
        {
            ArgumentException.ThrowIfNullOrEmpty(plainKey);
            ArgumentNullException.ThrowIfNull(binding);
            if (!IsConfigured)
            {
                throw new InvalidOperationException(AICustomerKeyMessages.EncryptionKeyNotConfigured);
            }

            string associatedData = binding.IsPlatform
                ? string.Create(CultureInfo.InvariantCulture, $"{PlatformAssociatedDataPrefix}|{binding.ProviderId}|{options.Value.MasterKeyId}")
                : string.Create(CultureInfo.InvariantCulture, $"{AssociatedDataPrefix}|{binding.AccountId}|{binding.ProviderId}|{options.Value.MasterKeyId}");
            return ConversionHelper.ToCipherBytes(HashEncryption.Encrypt(plainKey, options.Value.MasterKey, associatedData));
        }

        /// <summary>
        /// Decrypts a stored client key. The master key is chosen by the stored master key identifier: the current key, or the one of AIAssistantSecurity:PreviousKeys with that identifier. The bytes
        /// become the URL-safe Base64 text through ConversionHelper.ToCipherText and are read with the owner binding as associated data; a value made before the binding existed (no associated data)
        /// is read with none while AIAssistantSecurity:AllowUnboundKeys is true.
        /// </summary>
        /// <param name="cipherBytes">The raw bytes of nonce, authentication tag and cipher text.</param>
        /// <param name="binding">The account, provider and master key identifier stored with the key.</param>
        /// <returns>The plain API key.</returns>
        /// <exception cref="InvalidOperationException">The master key is not configured, or the stored identifier is not the current one and no valid previous key has it; the message holds no key.</exception>
        /// <exception cref="CryptographicException">The value was changed, was made for another owner or another master key, or has no binding while unbound keys are refused.</exception>
        public string Decrypt(byte[] cipherBytes, AIKeyBinding binding)
        {
            ArgumentNullException.ThrowIfNull(cipherBytes);
            ArgumentNullException.ThrowIfNull(binding);
            if (!IsConfigured)
            {
                throw new InvalidOperationException(AICustomerKeyMessages.EncryptionKeyNotConfigured);
            }

            var setting = options.Value;
            string keyId = (binding.MasterKeyId ?? string.Empty).Trim();
            string masterKey = setting.MasterKey;
            if (keyId.Length == 0)
            {
                keyId = setting.MasterKeyId;
            }
            else if (!string.Equals(keyId, setting.MasterKeyId, StringComparison.Ordinal))
            {
                Span<byte> buffer = stackalloc byte[AIAssistantSecuritySetting.MasterKeyByteLength];
                if (!setting.PreviousKeys.TryGetValue(keyId, out string? previous)
                    || !Convert.TryFromBase64String(previous, buffer, out int written)
                    || written != AIAssistantSecuritySetting.MasterKeyByteLength)
                {
                    throw new InvalidOperationException(AICustomerKeyMessages.EncryptionKeyIdUnknown);
                }

                masterKey = previous;
            }

            string cipherText = ConversionHelper.ToCipherText(cipherBytes);
            string associatedData = binding.IsPlatform
                ? string.Create(CultureInfo.InvariantCulture, $"{PlatformAssociatedDataPrefix}|{binding.ProviderId}|{keyId}")
                : string.Create(CultureInfo.InvariantCulture, $"{AssociatedDataPrefix}|{binding.AccountId}|{binding.ProviderId}|{keyId}");
            try
            {
                return HashEncryption.Decrypt(cipherText, masterKey, associatedData);
            }
            catch (CryptographicException) when (setting.AllowUnboundKeys && !binding.IsPlatform)
            {
                return HashEncryption.Decrypt(cipherText, masterKey, null);
            }
        }
    }
}
