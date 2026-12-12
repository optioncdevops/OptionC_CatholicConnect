namespace CatholicConnect.AIAssistant.Application.Services.AIProvider
{
    /// <summary>
    /// Calls the model provider of one key: reads the key row, refuses a key that is not usable, decrypts a client key (and a platform key kept as cipher text, bound to its provider) with the master key or looks up a platform key by name in the settings,
    /// picks the adapter by the provider kind and calls it. Used by the connection test, the staff test message and the portal chat, so all three take the same path. The plain key lives only
    /// inside the call and is never logged, stored or returned. It reports a failure as an AIAdapterError; a database failure throws and is handled by the calling service.
    /// </summary>
    public class AIModelCallService(IAIModelCallRepository repository, IAIKeyEncryptionService encryption, IAIPlatformKeyProvider platformKeys, IAIProviderAdapterResolver resolver, TimeProvider timeProvider, ILogger<AIModelCallService> logger): IAIModelCallService
    {
        /// <summary>
        /// Calls the provider of a key.
        /// </summary>
        /// <param name="request">The key id, the model code, the prompt blocks and the turns.</param>
        /// <returns>The adapter answer, or an error: KeyUnavailable (no such key, not Active or expired when the status counts, no master key, a damaged cipher text, no platform key value), NoAdapter, or what the adapter maps.</returns>
        public async Task<AIAdapterResponse> CallAsync(AIModelCallRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var failed = new AIAdapterResponse { Error = AIAdapterError.KeyUnavailable };
            var key = await repository.GetKeyForUseAsync(request.CredentialId);
            if (key is null)
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.KeyNotReadable, request.CredentialId, AIChatLogMessages.ReasonNotFound);
                return failed;
            }

            if (!request.IgnoreKeyStatus && (key.Status != AIKeyStatus.Active || (key.ExpiresOn is not null && key.ExpiresOn <= timeProvider.GetUtcNow().UtcDateTime)))
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.KeyNotReadable, key.Id, AIChatLogMessages.ReasonNotActive);
                return failed;
            }

            var adapter = resolver.Resolve(key.ProviderKind);
            if (adapter is null)
            {
                failed.Error = AIAdapterError.NoAdapter;
                return failed;
            }

            string? plainKey = null;
            try
            {
                bool isClient = key.Source == AIKeyStatus.ClientSource;
                bool hasCipher = key.CipherText is { Length: > 0 };
                plainKey = isClient || (string.IsNullOrWhiteSpace(key.KeyRef) && hasCipher)
                    ? hasCipher ? encryption.Decrypt(key.CipherText!, new AIKeyBinding { AccountId = key.AccountId ?? 0, ProviderId = key.ProviderId, MasterKeyId = key.MasterKeyId, IsPlatform = !isClient }) : null
                    : string.IsNullOrWhiteSpace(key.KeyRef) ? null : platformKeys.GetKey(key.KeyRef);
            }
            catch (Exception ex) when (ex is InvalidOperationException or CryptographicException or FormatException)
            {
                AppLogger.LogWarning(logger, null, AIChatLogMessages.KeyNotReadable, key.Id, AIChatLogMessages.ReasonUnreadable);
            }

            if (string.IsNullOrWhiteSpace(plainKey))
            {
                return failed;
            }

            return await adapter.SendAsync(new AIAdapterRequest
            {
                ApiKey = plainKey,
                BaseUrl = key.BaseUrl,
                ModelCode = request.ModelCode,
                MaxOutputTokens = request.MaxOutputTokens,
                SystemBlocks = request.SystemBlocks,
                Turns = request.Turns
            });
        }
    }
}
