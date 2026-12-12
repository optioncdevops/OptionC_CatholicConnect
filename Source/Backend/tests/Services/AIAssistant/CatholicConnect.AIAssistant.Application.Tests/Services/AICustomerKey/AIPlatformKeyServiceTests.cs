namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for the platform key add of <see cref="AICustomerKeyService"/> (owner decision 2026-12-08: staff add a platform key on the AI Keys page, stored encrypted like a client key): every outcome with its exact
    /// status code and message, that only cipher text bound to the provider reaches the repository, that the plain key is never stored, returned or logged, and the encryption round trip with the platform binding.
    /// </summary>
    public class AIPlatformKeyServiceTests
    {
        private const string PlainKey = "xai-SECRET-platform-abcd1234wxyz";

        private readonly FakeAICustomerKeyRepository _repository = new();
        private readonly CapturingLogger<AICustomerKeyService> _logger = new();
        private readonly IOptions<AIAssistantSecuritySetting> _settings = TestSecurity.Configured();

        private AICustomerKeyService Service(UserContextData? user = null, IOptions<AIAssistantSecuritySetting>? settings = null)
        {
            return new AICustomerKeyService(_repository, new AIKeyEncryptionService(settings ?? _settings), user ?? TestUsers.SignedIn(), _logger);
        }

        private static AIPlatformKeyDTO Input(string key = PlainKey, string label = "OptionC xAI")
        {
            return new AIPlatformKeyDTO { ProviderId = 4, Label = label, ApiKey = key };
        }

        /// <summary>
        /// A valid key answers 201 "Saved successfully." with the new id, and the repository gets only the provider, the trimmed label, the cipher text, the master key id and the last four characters.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_ValidKey_ReturnsCreatedAndStoresOnlyCipherText()
        {
            var result = await Service().AddAIPlatformKeyAsync(Input(label: "  OptionC xAI  "));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(15, result.ResultData);
            var stored = _repository.StoredPlatform!;
            Assert.Equal(4, stored.ProviderId);
            Assert.Equal("OptionC xAI", stored.Label);
            Assert.Equal(TestSecurity.MasterKeyId, stored.MasterKeyId);
            Assert.Equal("wxyz", stored.Last4);
            Assert.NotEmpty(stored.CipherText);
            Assert.False(stored.CipherText.AsSpan().IndexOf(Encoding.UTF8.GetBytes(PlainKey)) >= 0);
            Assert.DoesNotContain(typeof(AIPlatformKeyStoreDTO).GetProperties(), property => property.Name == nameof(AIPlatformKeyDTO.ApiKey));
            Assert.Equal(1, _repository.Calls);
        }

        /// <summary>
        /// The stored cipher text decrypts to the trimmed plain key with the master key and the PLATFORM binding (platform|ProviderId|MasterKeyId); it does not decrypt for another provider, for the client binding
        /// of the same provider, or without the binding.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_KeyWithOuterSpaces_RoundTripsWithThePlatformBindingOnly()
        {
            await Service().AddAIPlatformKeyAsync(Input("  " + PlainKey + "\n"));

            string text = System.Buffers.Text.Base64Url.EncodeToString(_repository.StoredPlatform!.CipherText);
            string masterKey = _settings.Value.MasterKey;
            Assert.Equal(PlainKey, HashEncryption.Decrypt(text, masterKey, "platform|4|" + TestSecurity.MasterKeyId));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(text, masterKey, "platform|5|" + TestSecurity.MasterKeyId));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(text, masterKey, "AIKey|0|4|" + TestSecurity.MasterKeyId));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(text, masterKey));
            var service = new AIKeyEncryptionService(_settings);
            Assert.Equal(PlainKey, service.Decrypt(_repository.StoredPlatform.CipherText, new AIKeyBinding { ProviderId = 4, IsPlatform = true, MasterKeyId = TestSecurity.MasterKeyId }));
            Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(_repository.StoredPlatform.CipherText, new AIKeyBinding { ProviderId = 4, IsPlatform = false }));
        }

        /// <summary>
        /// Neither the answer nor any log line holds the plain key, on a success and on a repository failure.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_AnyOutcome_NeverCarriesOrLogsTheKey()
        {
            var created = await Service().AddAIPlatformKeyAsync(Input());
            _repository.Throws = true;
            var failed = await Service().AddAIPlatformKeyAsync(Input());

            Assert.DoesNotContain(PlainKey, System.Text.Json.JsonSerializer.Serialize(created), StringComparison.Ordinal);
            Assert.DoesNotContain(PlainKey, System.Text.Json.JsonSerializer.Serialize(failed), StringComparison.Ordinal);
            Assert.NotEmpty(_logger.Entries);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
        }

        /// <summary>
        /// A provider that is not active (-1) answers 400 with its message; a label the provider already has (-2) answers 409; neither returns an id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_RefusedByTheProcedure_ReturnsBadRequestOrConflict()
        {
            _repository.Saved = new AICustomerApiKeySaveResult { Id = AIPlatformKeyOutcome.ProviderInvalid };
            var provider = await Service().AddAIPlatformKeyAsync(Input());
            _repository.Saved = new AICustomerApiKeySaveResult { Id = AIPlatformKeyOutcome.LabelExists };
            var label = await Service().AddAIPlatformKeyAsync(Input());

            Assert.Equal((ErrorCodes.BadRequest, AICustomerKeyMessages.ProviderInvalid), (provider.StatusCode, provider.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, AICustomerKeyMessages.PlatformKeyLabelExists), (label.StatusCode, label.StatusMessage));
            Assert.Null(provider.ResultData);
            Assert.Null(label.ResultData);
        }

        /// <summary>
        /// Without a usable master key nothing is encrypted or stored and the answer is 500 "The encryption key is not configured."; no user is 401; a repository failure is 500 with the standard text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_NoMasterKeyNoUserOrFailure_AreRefused()
        {
            var noKey = await Service(settings: TestSecurity.With("<set-locally>")).AddAIPlatformKeyAsync(Input());
            Assert.Null(_repository.StoredPlatform);
            var anonymous = await Service(TestUsers.Anonymous()).AddAIPlatformKeyAsync(Input());
            _repository.Throws = true;
            var failed = await Service().AddAIPlatformKeyAsync(Input());

            Assert.Equal((ErrorCodes.InternalServerError, AICustomerKeyMessages.EncryptionKeyNotConfigured), (noKey.StatusCode, noKey.StatusMessage));
            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        /// <summary>
        /// A null input is refused with an exception.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAIPlatformKeyAsync(null!));
        }

        /// <summary>
        /// A client key still reads exactly as before: the client binding and an unbound value (made before the binding existed) round trip, and a platform key never falls back to the unbound read.
        /// </summary>
        [Fact]
        public void ClientKeys_StayByteCompatible_AndPlatformKeysNeverFallBack()
        {
            var service = new AIKeyEncryptionService(_settings);
            string masterKey = _settings.Value.MasterKey;
            byte[] clientCipher = service.Encrypt(PlainKey, new AIKeyBinding { AccountId = 5, ProviderId = 1 });
            byte[] legacyCipher = ConversionHelper.ToCipherBytes(HashEncryption.Encrypt(PlainKey, masterKey));

            Assert.Equal(PlainKey, HashEncryption.Decrypt(System.Buffers.Text.Base64Url.EncodeToString(clientCipher), masterKey, "AIKey|5|1|" + TestSecurity.MasterKeyId));
            Assert.Equal(PlainKey, service.Decrypt(clientCipher, new AIKeyBinding { AccountId = 5, ProviderId = 1 }));
            Assert.Equal(PlainKey, service.Decrypt(legacyCipher, new AIKeyBinding { AccountId = 5, ProviderId = 1 }));
            Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(legacyCipher, new AIKeyBinding { ProviderId = 1, IsPlatform = true }));
        }
    }
}