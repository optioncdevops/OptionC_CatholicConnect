namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for the whole-key edit of <see cref="AICustomerKeyService.UpdateAIKeyAsync"/> (owner request 2026-12-10, "Edit Key"): the label rules of a platform key and of a client key, a new key value that is encrypted
    /// with the binding of its owner and never stored, logged or returned in plain text, a blank key value that keeps the stored key, the length rule that depends on the kind of key, the master key check, and every
    /// outcome of the procedure mapped to its status and message.
    /// </summary>
    public class AIKeyEditServiceTests
    {
        private const string PlainKey = "sk-ant-api03-SECRET-abcd1234wxyz";

        private readonly FakeAICustomerKeyRepository _repository = new();
        private readonly CapturingLogger<AICustomerKeyService> _logger = new();
        private readonly IOptions<AIAssistantSecuritySetting> _settings = TestSecurity.Configured();

        private AICustomerKeyService Service(UserContextData? user = null, IOptions<AIAssistantSecuritySetting>? settings = null)
        {
            return new AICustomerKeyService(_repository, new AIKeyEncryptionService(settings ?? _settings), user ?? TestUsers.SignedIn(), _logger);
        }

        private void UseClientKey()
        {
            _repository.EditTarget = new AIKeyEditTargetResult { Id = 9, AccountId = 5, ProviderId = 1, Source = AIKeyStatus.ClientSource, Label = "Client key" };
        }

        /// <summary>
        /// A new key value of a platform key is trimmed, encrypted with the platform binding (its provider and master key id) and only the cipher text, the master key id and the last four characters reach the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_PlatformKeyWithNewKey_StoresCipherBoundToItsProvider()
        {
            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared", ApiKey = "  " + PlainKey + "  " });

            var stored = _repository.KeyUpdateInput!;
            var encryption = new AIKeyEncryptionService(_settings);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(PlainKey, encryption.Decrypt(stored.CipherText!, new AIKeyBinding { ProviderId = 2, IsPlatform = true, MasterKeyId = stored.MasterKeyId }));
            Assert.ThrowsAny<CryptographicException>(() => encryption.Decrypt(stored.CipherText!, new AIKeyBinding { ProviderId = 3, IsPlatform = true, MasterKeyId = stored.MasterKeyId }));
            Assert.Equal((TestSecurity.MasterKeyId, "wxyz"), (stored.MasterKeyId, stored.Last4));
        }

        /// <summary>
        /// A new key value of a client key is encrypted with the binding of ITS account and provider: another account cannot decrypt it, so an own key can never be copied to another customer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_ClientKeyWithNewKey_StoresCipherBoundToItsAccountAndProvider()
        {
            UseClientKey();

            await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, ApiKey = PlainKey });

            var stored = _repository.KeyUpdateInput!;
            var encryption = new AIKeyEncryptionService(_settings);
            Assert.Equal(PlainKey, encryption.Decrypt(stored.CipherText!, new AIKeyBinding { AccountId = 5, ProviderId = 1, MasterKeyId = stored.MasterKeyId }));
            Assert.ThrowsAny<CryptographicException>(() => encryption.Decrypt(stored.CipherText!, new AIKeyBinding { AccountId = 6, ProviderId = 1, MasterKeyId = stored.MasterKeyId }));
            Assert.ThrowsAny<CryptographicException>(() => encryption.Decrypt(stored.CipherText!, new AIKeyBinding { ProviderId = 1, IsPlatform = true, MasterKeyId = stored.MasterKeyId }));
        }

        /// <summary>
        /// A null, empty or blank key value keeps the stored key: no cipher text, master key id or last characters are passed.
        /// </summary>
        /// <param name="apiKey">The key value of the request.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("     ")]
        public async Task UpdateAIKeyAsync_BlankKey_KeepsTheStoredKey(string? apiKey)
        {
            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared", ApiKey = apiKey, TokenLimit = 10 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(_repository.KeyUpdateInput!.CipherText);
            Assert.Null(_repository.KeyUpdateInput.MasterKeyId);
            Assert.Null(_repository.KeyUpdateInput.Last4);
        }

        /// <summary>
        /// Changing only the limit with no key value does not need the master key: an unconfigured encryption key does not stop it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_NoKeyAndNoMasterKey_StillUpdates()
        {
            var result = await Service(settings: TestSecurity.With(string.Empty)).UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.NotNull(_repository.KeyUpdateInput);
        }

        /// <summary>
        /// A new key value with no valid master key answers 500 "The encryption key is not configured.", writes nothing and logs no key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_NewKeyWithoutMasterKey_ReturnsInternalServerErrorAndWritesNothing()
        {
            var result = await Service(settings: TestSecurity.With("not-a-key")).UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared", ApiKey = PlainKey });

            Assert.Equal((ErrorCodes.InternalServerError, AICustomerKeyMessages.EncryptionKeyNotConfigured), (result.StatusCode, result.StatusMessage));
            Assert.Null(_repository.KeyUpdateInput);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
        }

        /// <summary>
        /// A client key accepts at most 500 characters (the client add rule) and a platform key at most 512 (the platform add rule): 501 characters are refused for a client key only.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_KeyLength_FollowsTheKindOfKey()
        {
            string longKey = new('k', AICustomerApiKeyLimits.ApiKeyMaxLength + 1);
            UseClientKey();
            var client = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, ApiKey = longKey });
            Assert.Equal((ErrorCodes.BadRequest, AICustomerKeyMessages.ApiKeyTooLong), (client.StatusCode, client.StatusMessage));
            Assert.Null(_repository.KeyUpdateInput);

            _repository.EditTarget = new AIKeyEditTargetResult { Id = 9, ProviderId = 2, Source = AIKeyStatus.PlatformSource, Label = "Shared" };
            var platform = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared", ApiKey = longKey });
            Assert.Equal(ErrorCodes.Success, platform.StatusCode);
            Assert.NotNull(_repository.KeyUpdateInput!.CipherText);
        }

        /// <summary>
        /// A null label keeps the stored label; a label is trimmed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_Label_IsKeptWhenNullAndTrimmedOtherwise()
        {
            await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9 });
            Assert.Null(_repository.KeyUpdateInput!.Label);

            await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "   Renamed key   " });
            Assert.Equal("Renamed key", _repository.KeyUpdateInput.Label);
        }

        /// <summary>
        /// A platform key needs a label: a blank one answers 400 and writes nothing.
        /// </summary>
        /// <param name="label">The blank label.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("")]
        [InlineData("    ")]
        public async Task UpdateAIKeyAsync_PlatformKeyBlankLabel_ReturnsBadRequestWithoutWriting(string label)
        {
            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = label, ApiKey = PlainKey });

            Assert.Equal((ErrorCodes.BadRequest, AICustomerKeyMessages.PlatformKeyLabelRequired), (result.StatusCode, result.StatusMessage));
            Assert.Null(_repository.KeyUpdateInput);
        }

        /// <summary>
        /// A client key with a blank label gets the default label "Client key", as when it is added.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_ClientKeyBlankLabel_UsesTheDefaultLabel()
        {
            UseClientKey();

            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "  " });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(AICustomerApiKeyLimits.DefaultLabel, _repository.KeyUpdateInput!.Label);
        }

        /// <summary>
        /// Every outcome of the procedure that is new with the whole-key edit maps to its status and message: a duplicate platform label 409, a blank label 400, an incomplete key value 400.
        /// </summary>
        /// <param name="rows">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIKeyUpdateOutcome.LabelExists, ErrorCodes.Conflict, AICustomerKeyMessages.PlatformKeyLabelExists)]
        [InlineData(AIKeyUpdateOutcome.LabelInvalid, ErrorCodes.BadRequest, AICustomerKeyMessages.PlatformKeyLabelRequired)]
        [InlineData(AIKeyUpdateOutcome.KeyInvalid, ErrorCodes.BadRequest, AICustomerKeyMessages.ApiKeyRequired)]
        public async Task UpdateAIKeyAsync_NewOutcomes_MapToStatusAndMessage(int rows, int code, string message)
        {
            _repository.KeyUpdated = new AIRowsAffectedResult { RowsAffected = rows };

            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// The plain key never reaches a log or a message, even when the repository fails: the 500 answer is the standard text and nothing logged holds the key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_RepositoryFailsWithANewKey_NeverLogsOrReturnsThePlainKey()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared", ApiKey = PlainKey });

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(PlainKey, StringComparison.Ordinal));
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A request without a user reads and writes nothing, even with a new key value.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, Label = "Shared", ApiKey = PlainKey });

            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }
    }
}
