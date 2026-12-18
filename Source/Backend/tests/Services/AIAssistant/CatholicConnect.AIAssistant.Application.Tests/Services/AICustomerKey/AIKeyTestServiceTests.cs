namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for <see cref="AIKeyTestService"/>: the connection test of one key (Active on success, Invalid only when the provider refuses the key, unchanged for every other failure, no key in any answer
    /// or log) and the staff test message of one AI customer (the account access chain without a user, the same path as the chat, the usage recorded against the account).
    /// </summary>
    public class AIKeyTestServiceTests
    {
        private readonly FakeAIModelCallRepository _repository = new();
        private readonly FakeAIModelCallService _modelCall = new();
        private readonly CapturingLogger<AIKeyTestService> _logger = new();

        private AIKeyTestService Service(UserContextData? user = null)
        {
            return new AIKeyTestService(_repository, _modelCall, user ?? TestUsers.SignedIn(), Options.Create(new AIChatSetting()), _logger);
        }

        // ---- TestAIKey ----

        /// <summary>
        /// A key the provider accepts is set Active as the staff user, the call uses the model from the database with a tiny token limit and ignores the key status, and the answer is 200 with the details.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task TestAIKeyAsync_ProviderAccepts_SetsTheKeyActive()
        {
            _repository.Key!.Status = AIKeyStatus.Invalid;

            var result = await Service().TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(AIKeyTestMessages.TestPassed, result.StatusMessage);
            var test = Assert.IsType<AIKeyTestResult>(result.ResultData);
            Assert.True(test.IsValid);
            Assert.Equal((9, AIKeyStatus.Active, "None", "model-from-the-database"), (test.KeyId, test.Status, test.ErrorKind, test.ModelCode));
            Assert.Equal((120L, 30L), (test.InputTokens, test.OutputTokens));
            var call = Assert.Single(_modelCall.Requests);
            Assert.Equal((9, "model-from-the-database", 256, true), (call.CredentialId, call.ModelCode, call.MaxOutputTokens, call.IgnoreKeyStatus));
            Assert.Equal(AIKeyTestMessages.ConnectionTestText, call.Turns[0].Text);
            var change = Assert.Single(_repository.StatusChanges);
            Assert.Equal((9, AIKeyStatus.Active, 7), (change.Id, change.Status, change.UpdatedBy));
        }

        /// <summary>
        /// A provider that refuses the key sets it Invalid with a 422 and the reason for the staff.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task TestAIKeyAsync_ProviderRefusesTheKey_SetsTheKeyInvalid()
        {
            _modelCall.Response = ChatTestData.Failure(AIAdapterError.AuthFailed);

            var result = await Service().TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(AIKeyTestMessages.AuthFailed, result.StatusMessage);
            var test = Assert.IsType<AIKeyTestResult>(result.ResultData);
            Assert.False(test.IsValid);
            Assert.Equal((AIKeyStatus.Invalid, "AuthFailed"), (test.Status, test.ErrorKind));
            Assert.Equal(AIKeyStatus.Invalid, Assert.Single(_repository.StatusChanges).Status);
        }

        /// <summary>
        /// Every other failure leaves the key status as it is, says why, and maps to 422 (the key or setup) or 503 (the provider is busy or unreachable).
        /// </summary>
        /// <param name="error">The adapter error.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIAdapterError.NoAdapter, ErrorCodes.UnprocessableEntity, AIKeyTestMessages.NoAdapter)]
        [InlineData(AIAdapterError.KeyUnavailable, ErrorCodes.UnprocessableEntity, AIKeyTestMessages.KeyUnavailable)]
        [InlineData(AIAdapterError.UrlRefused, ErrorCodes.UnprocessableEntity, AIKeyTestMessages.UrlRefused)]
        [InlineData(AIAdapterError.BadRequest, ErrorCodes.UnprocessableEntity, AIKeyTestMessages.BadRequest)]
        [InlineData(AIAdapterError.Forbidden, ErrorCodes.UnprocessableEntity, AIKeyTestMessages.Forbidden)]
        [InlineData(AIAdapterError.RateLimited, AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Unreachable)]
        [InlineData(AIAdapterError.Unavailable, AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Unreachable)]
        [InlineData(AIAdapterError.Timeout, AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Unreachable)]
        [InlineData(AIAdapterError.Other, AIAssistantErrorCodes.ServiceUnavailable, AIKeyTestMessages.Other)]
        public async Task TestAIKeyAsync_OtherFailures_LeaveTheStatusAlone(AIAdapterError error, int code, string message)
        {
            _modelCall.Response = ChatTestData.Failure(error);

            var result = await Service().TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            var test = Assert.IsType<AIKeyTestResult>(result.ResultData);
            Assert.Equal((AIKeyStatus.Active, error.ToString()), (test.Status, test.ErrorKind));
            Assert.Empty(_repository.StatusChanges);
        }

        /// <summary>
        /// An unknown key is 404, a provider with no model is 422 and no provider call is made; no user is 401.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task TestAIKeyAsync_UnknownKeyNoModelOrNoUser_IsRefusedWithNoCall()
        {
            _repository.Key = null;
            var missing = await Service().TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });
            _repository.Key = ChatTestData.ClientKey([1]);
            _repository.Model = null;
            var noModel = await Service().TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });
            var anonymous = await Service(TestUsers.Anonymous()).TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(AICustomerKeyMessages.KeyNotFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.UnprocessableEntity, noModel.StatusCode);
            Assert.Equal(AIKeyTestMessages.NoModel, noModel.StatusMessage);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Empty(_modelCall.Requests);
        }

        /// <summary>
        /// A database failure is a 500 with the standard message and is logged, with no key in the log; a null input is refused with an exception.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task TestAIKeyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().TestAIKeyAsync(new AIKeyTestDTO { Id = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, message => message.Contains("connection test of AI key 9 failed", StringComparison.Ordinal));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().TestAIKeyAsync(null!));
        }

        // ---- SendAICustomerTestMessage ----

        /// <summary>
        /// A test message resolves the account itself (no user), calls the provider with a short system text and the default message, records the usage against the account (user 0, no conversation) and returns the
        /// reply, the token counts and the weighted tokens.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAICustomerTestMessageAsync_Customer_CallsTheProviderAndRecordsTheUsage()
        {
            _modelCall.Response = ChatTestData.Answer("I am working.");

            var result = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var reply = Assert.IsType<AITestMessageResult>(result.ResultData);
            Assert.Equal("I am working.", reply.Reply);
            Assert.Equal(("model-from-the-database", AIKeyStatus.ClientSource), (reply.ModelCode, reply.KeySource));
            Assert.Equal((120L, 30L, 400L, 50L), (reply.InputTokens, reply.OutputTokens, reply.CacheReadTokens, reply.CacheWriteTokens));
            Assert.Equal((1000L, 1L), (reply.WeightedTokens, reply.RequestId));
            var call = Assert.Single(_modelCall.Requests);
            Assert.Equal((9, "model-from-the-database", 512, false), (call.CredentialId, call.ModelCode, call.MaxOutputTokens, call.IgnoreKeyStatus));
            Assert.Equal(AIKeyTestMessages.DefaultTestText, call.Turns[0].Text);
            Assert.Equal(AIKeyTestMessages.TestSystemText, call.SystemBlocks[0].Text);
            var usage = Assert.Single(_repository.Usage);
            Assert.Equal((5, 0, 11, 22), (usage.AccountId, usage.UserId, usage.DioceseId, usage.ParishId ?? 0));
            Assert.Null(usage.ConversationId);
            Assert.Equal((AIKeyStatus.ClientSource, AIChatLimits.OutcomeOk), (usage.KeySource, usage.Outcome));
        }

        /// <summary>
        /// MANY KEYS PER CUSTOMER: the staff test message uses the key the access resolution returned for the default model (here a platform Grok key 31 of provider 4) on the provider call and on the usage row.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAICustomerTestMessageAsync_ResolvedModelOfAnotherKey_UsesThatKeyAndRecordsIt()
        {
            _repository.AccountAccess!.CredentialId = 31;
            _repository.AccountAccess.KeySource = AIKeyStatus.PlatformSource;
            _repository.AccountAccess.ProviderId = 4;
            _repository.AccountAccess.ModelId = 21;
            _repository.AccountAccess.ModelCode = "grok-model-code";

            var result = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var call = Assert.Single(_modelCall.Requests);
            Assert.Equal((31, "grok-model-code"), (call.CredentialId, call.ModelCode));
            var usage = Assert.Single(_repository.Usage);
            Assert.Equal((31, AIKeyStatus.PlatformSource, 4, 21), (usage.CredentialId, usage.KeySource, usage.ProviderId, usage.ModelId));
        }

        /// <summary>
        /// The staff message text is passed on, cut to the limit; a blank one becomes the default text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAICustomerTestMessageAsync_MessageText_IsPassedOn()
        {
            await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5, Message = "  say hello  " });
            await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5, Message = "   " });

            Assert.Equal(["say hello", AIKeyTestMessages.DefaultTestText], _modelCall.Requests.Select(request => request.Turns[0].Text));
        }

        /// <summary>
        /// An unknown customer is 404; a customer that cannot be used (off, no key, invalid key, no model, limit reached, no budget) is 422 with a staff text and no provider call.
        /// </summary>
        /// <param name="reason">The reason code.</param>
        /// <param name="expected">The expected staff text.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIAssistantReason.Disabled, AIKeyTestMessages.AccountDisabled)]
        [InlineData(AIAssistantReason.NoKey, AIKeyTestMessages.AccountNoKey)]
        [InlineData(AIAssistantReason.KeyInvalid, AIKeyTestMessages.AccountKeyInvalid)]
        [InlineData(AIAssistantReason.NoModel, AIKeyTestMessages.NoModel)]
        [InlineData(AIAssistantReason.LimitReached, AIKeyTestMessages.AccountLimitReached)]
        public async Task SendAICustomerTestMessageAsync_CustomerCannotBeUsed_IsRefusedWithAStaffText(AIAssistantReason reason, string expected)
        {
            _repository.AccountAccess!.ReasonCode = (int)reason;

            var result = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(expected, result.StatusMessage);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_repository.Usage);
        }

        /// <summary>
        /// An unknown account (no row, no account id, reason NoAccount), a missing key in the answer and no user are refused with no provider call.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAICustomerTestMessageAsync_UnknownAccountOrNoUser_IsRefused()
        {
            _repository.AccountAccess = null;
            var none = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });
            _repository.AccountAccess = ChatTestData.OkAccess();
            _repository.AccountAccess.AccountId = null;
            _repository.AccountAccess.ReasonCode = (int)AIAssistantReason.NoAccount;
            var noAccount = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });
            _repository.AccountAccess = ChatTestData.OkAccess();
            _repository.AccountAccess.CredentialId = null;
            var noKeyRow = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });
            var anonymous = await Service(TestUsers.Anonymous()).SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(AICustomerKeyMessages.AccountNotFound, none.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, noAccount.StatusCode);
            Assert.Equal(ErrorCodes.UnprocessableEntity, noKeyRow.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Empty(_modelCall.Requests);
        }

        /// <summary>
        /// A provider failure writes an error usage row, answers 422 or 503 and marks the key Invalid only when the provider refused it.
        /// </summary>
        /// <param name="error">The adapter error.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="invalid">Whether the key is marked Invalid.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIAdapterError.AuthFailed, ErrorCodes.UnprocessableEntity, true)]
        [InlineData(AIAdapterError.NoAdapter, ErrorCodes.UnprocessableEntity, false)]
        [InlineData(AIAdapterError.KeyUnavailable, ErrorCodes.UnprocessableEntity, false)]
        [InlineData(AIAdapterError.Forbidden, ErrorCodes.UnprocessableEntity, false)]
        [InlineData(AIAdapterError.RateLimited, AIAssistantErrorCodes.ServiceUnavailable, false)]
        [InlineData(AIAdapterError.Timeout, AIAssistantErrorCodes.ServiceUnavailable, false)]
        public async Task SendAICustomerTestMessageAsync_ProviderFails_RecordsAnErrorRow(AIAdapterError error, int code, bool invalid)
        {
            _modelCall.Response = ChatTestData.Failure(error);

            var result = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Null(result.ResultData);
            var usage = Assert.Single(_repository.Usage);
            Assert.Equal((AIChatLimits.OutcomeError, error.ToString()), (usage.Outcome, usage.ErrorCode));
            Assert.Equal(invalid, _repository.StatusChanges.Count == 1);
        }

        /// <summary>
        /// A reply that breaks a safety rule is replaced by the standard text in the staff answer too, and the usage failing to record does not lose the reply.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAICustomerTestMessageAsync_UnsafeReplyAndUsageFailure_ReplacesTheReplyAndStillAnswers()
        {
            _modelCall.Response = ChatTestData.Answer("The key is sk-ant-api03-abcdefghijklmnopqrstuvwxyz0123456789");
            _repository.UsageThrows = true;

            var result = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var reply = Assert.IsType<AITestMessageResult>(result.ResultData);
            Assert.Equal(AIChatMessages.RefusedSensitiveReplyEn, reply.Reply);
            Assert.Equal((0L, 0L), (reply.WeightedTokens, reply.RequestId));
            Assert.Contains(_logger.Entries, message => message.Contains("was not recorded", StringComparison.Ordinal));
        }

        /// <summary>
        /// A database failure is a 500 with the standard message; a null input is refused with an exception.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAICustomerTestMessageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SendAICustomerTestMessageAsync(new AICustomerTestMessageDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SendAICustomerTestMessageAsync(null!));
        }
    }
}
