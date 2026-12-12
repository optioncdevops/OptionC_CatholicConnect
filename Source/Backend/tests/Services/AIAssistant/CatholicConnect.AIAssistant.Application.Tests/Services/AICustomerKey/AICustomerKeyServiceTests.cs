namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for <see cref="AICustomerKeyService"/>: the pickers, and the save of a client key with its exact status code and message for every outcome: created, account not found, provider not
    /// active, master key missing, no user, repository failure. The plain key must never be stored, returned or logged.
    /// </summary>
    public class AICustomerKeyServiceTests
    {
        private const string PlainKey = "sk-ant-api03-SECRET-abcd1234wxyz";

        private readonly FakeAICustomerKeyRepository _repository = new();
        private readonly CapturingLogger<AICustomerKeyService> _logger = new();
        private readonly IOptions<AIAssistantSecuritySetting> _settings = TestSecurity.Configured();

        private AICustomerKeyService Service(UserContextData? user = null, IOptions<AIAssistantSecuritySetting>? settings = null)
        {
            return new AICustomerKeyService(_repository, new AIKeyEncryptionService(settings ?? _settings), user ?? TestUsers.SignedIn(), _logger);
        }

        private static AICustomerApiKeyDTO Input(string key = PlainKey, string? label = null)
        {
            return new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = key, Label = label };
        }

        /// <summary>
        /// The provider list is returned as the repository gave it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIProviderListAsync_Providers_ReturnsSuccessWithTheList()
        {
            var result = await Service().GetAIProviderListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Providers, result.ResultData);
        }

        /// <summary>
        /// A request without a user gets no provider list.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIProviderListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetAIProviderListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and no exception text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIProviderListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAIProviderListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain("fake failure", result.StatusMessage, StringComparison.Ordinal);
            Assert.Single(_logger.Entries);
        }

        /// <summary>
        /// The platform key list is returned as the repository gave it, and its items hold no key value.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIPlatformKeyListAsync_Keys_ReturnsSuccessWithTheListAndNoKeyValue()
        {
            var result = await Service().GetAIPlatformKeyListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.PlatformKeys, result.ResultData);
            string[] names = [.. typeof(AIPlatformKeyResult).GetProperties().Select(property => property.Name)];
            string[] expected = ["Id", "LimitPeriod", "Label", "Last4", "Models", "ProviderId", "ProviderName", "Status", "TokenLimit", "TokensRemaining", "TokensUsed"];
            Assert.Equal(expected.Order(), names.Order());
        }

        /// <summary>
        /// A request without a user gets no platform key list.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIPlatformKeyListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetAIPlatformKeyListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIPlatformKeyListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAIPlatformKeyListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// A saved key answers 201 with the new id; the repository gets cipher text that is not the plain key, the master key id, the last four characters and the default label.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_ValidKey_ReturnsCreatedAndStoresOnlyCipherText()
        {
            var result = await Service().SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            var saved = Assert.IsType<AICustomerApiKeySaveResult>(result.ResultData);
            Assert.Equal(15, saved.Id);
            Assert.Null(saved.ReplacedKeyId);
            var stored = _repository.Stored!;
            Assert.Equal(5, stored.AccountId);
            Assert.Equal(1, stored.ProviderId);
            Assert.Equal(AICustomerApiKeyLimits.DefaultLabel, stored.Label);
            Assert.Equal(TestSecurity.MasterKeyId, stored.MasterKeyId);
            Assert.Equal("wxyz", stored.Last4);
            Assert.NotEmpty(stored.CipherText);
            Assert.DoesNotContain(PlainKey, Convert.ToBase64String(stored.CipherText), StringComparison.Ordinal);
            Assert.False(stored.CipherText.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(PlainKey)) >= 0);
            Assert.DoesNotContain(typeof(AICustomerApiKeyStoreDTO).GetProperties(), property => property.Name == nameof(AICustomerApiKeyDTO.ApiKey));
        }

        /// <summary>
        /// A second key of the SAME provider replaces only that one: the result data names the saved key and the key it replaced (ReplacedKeyId), so the screen can say which key was disabled.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_ReplacesAKeyOfTheSameProvider_ReturnsReplacedKeyId()
        {
            _repository.Saved = new AICustomerApiKeySaveResult { Id = 16, ReplacedKeyId = 15 };

            var result = await Service().SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            var saved = Assert.IsType<AICustomerApiKeySaveResult>(result.ResultData);
            Assert.Equal((16, 15), (saved.Id, saved.ReplacedKeyId));
        }

        /// <summary>
        /// The stored cipher text decrypts back to the plain key with the master key and the owner binding of the account and provider (the round trip), it does not decrypt for another account, and the key is trimmed first.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_KeyWithOuterSpaces_StoresTheTrimmedKeyEncrypted()
        {
            await Service().SaveAICustomerKeyAsync(Input("  " + PlainKey + "  "));

            string text = System.Buffers.Text.Base64Url.EncodeToString(_repository.Stored!.CipherText);
            string decrypted = HashEncryption.Decrypt(text, _settings.Value.MasterKey, "AIKey|5|1|" + TestSecurity.MasterKeyId);
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(text, _settings.Value.MasterKey, "AIKey|6|1|" + TestSecurity.MasterKeyId));
            Assert.Equal(PlainKey, decrypted);
        }

        /// <summary>
        /// A label in the request is kept (trimmed).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_WithLabel_KeepsTheLabel()
        {
            await Service().SaveAICustomerKeyAsync(Input(label: "  Diocese key  "));

            Assert.Equal("Diocese key", _repository.Stored!.Label);
        }

        /// <summary>
        /// The answer and the log never carry the plain key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_ValidKey_AnswerNeverCarriesTheKey()
        {
            var result = await Service().SaveAICustomerKeyAsync(Input());

            Assert.DoesNotContain(PlainKey, System.Text.Json.JsonSerializer.Serialize(result), StringComparison.Ordinal);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
        }

        /// <summary>
        /// An account that does not exist (-1) answers 404 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_UnknownAccount_ReturnsNotFound()
        {
            _repository.Saved = new AICustomerApiKeySaveResult { Id = AICustomerApiKeyOutcome.AccountNotFound };

            var result = await Service().SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(AICustomerKeyMessages.AccountNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A provider that is not active (-2) answers 400 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_InvalidProvider_ReturnsBadRequest()
        {
            _repository.Saved = new AICustomerApiKeySaveResult { Id = AICustomerApiKeyOutcome.ProviderInvalid };

            var result = await Service().SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(AICustomerKeyMessages.ProviderInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// Without a usable master key the service answers 500 with the catalog message, logs it, and touches neither the repository nor the key.
        /// </summary>
        /// <param name="masterKey">A missing, placeholder, malformed or wrong-size master key.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("")]
        [InlineData("<set-locally>")]
        [InlineData("not base64 !!")]
        [InlineData("AAAA")]
        public async Task SaveAICustomerKeyAsync_MasterKeyMissingOrInvalid_ReturnsConfigurationFault(string masterKey)
        {
            var result = await Service(settings: TestSecurity.With(masterKey)).SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal("The encryption key is not configured.", result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Single(_logger.Entries);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
        }

        /// <summary>
        /// A request without a user is refused before the key is encrypted or stored.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_NoUser_ReturnsUnAuthorizedWithoutStoring()
        {
            var result = await Service(TestUsers.Anonymous()).SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message; neither the message nor the log holds the key or the failure text of the fake.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogsNoKey()
        {
            _repository.Throws = true;

            var result = await Service().SaveAICustomerKeyAsync(Input());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain(PlainKey, result.StatusMessage, StringComparison.Ordinal);
            Assert.Single(_logger.Entries);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
        }

        /// <summary>
        /// A null input is a programming error and throws before anything happens.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveAICustomerKeyAsync(null!));
        }
    }
}
