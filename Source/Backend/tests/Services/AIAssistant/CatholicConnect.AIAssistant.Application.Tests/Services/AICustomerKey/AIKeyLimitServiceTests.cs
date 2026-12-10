namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for the token limit and model part of the key actions of <see cref="AICustomerKeyService"/>: what the own key save, the platform key add and the key edit pass to the repository (a limit of
    /// null or 0 is no limit, a limit with no period counts as Total, the new model codes are trimmed and distinct), and how every procedure outcome maps to a status and message.
    /// </summary>
    public class AIKeyLimitServiceTests
    {
        private readonly FakeAICustomerKeyRepository _repository = new();
        private readonly CapturingLogger<AICustomerKeyService> _logger = new();

        private AICustomerKeyService Service(UserContextData? user = null)
        {
            return new AICustomerKeyService(_repository, new AIKeyEncryptionService(TestSecurity.Configured()), user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// An own key with a monthly limit, models and several new model codes passes them on; each code is trimmed, a repeat (any letter case) and a blank code are dropped.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKeyAsync_LimitAndModels_ArePassedToTheRepository()
        {
            var input = new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = "sk-ant-0123456789", TokenLimit = 2_000_000, LimitPeriod = AIKeyLimits.PeriodMonthly, ModelIds = [3, 4], NewModelCodes = ["  new-model  ", "gpt-4o", "NEW-MODEL", "   "] };

            var result = await Service().SaveAICustomerKeyAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal((2_000_000L, AIKeyLimits.PeriodMonthly), (_repository.Stored!.TokenLimit, _repository.Stored.LimitPeriod));
            Assert.Equal([3, 4], _repository.Stored.ModelIds!);
            Assert.Equal(["new-model", "gpt-4o"], _repository.Stored.NewModelCodes!);
        }

        /// <summary>
        /// A limit of 0 or null means no limit: nothing is passed (period included); a limit with no period counts as Total; blank new model codes become null.
        /// </summary>
        /// <param name="limit">The limit of the request.</param>
        /// <param name="period">The period of the request.</param>
        /// <param name="expectedLimit">The limit the repository gets.</param>
        /// <param name="expectedPeriod">The period the repository gets.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(null, null, null, null)]
        [InlineData(0L, 2, null, null)]
        [InlineData(500L, null, 500L, 1)]
        [InlineData(500L, 2, 500L, 2)]
        public async Task SaveAICustomerKeyAsync_NoLimitOrNoPeriod_IsNormalised(long? limit, int? period, long? expectedLimit, int? expectedPeriod)
        {
            var input = new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = "sk-ant-0123456789", TokenLimit = limit, LimitPeriod = period, NewModelCodes = ["   ", ""] };

            await Service().SaveAICustomerKeyAsync(input);

            Assert.Equal((expectedLimit, expectedPeriod), (_repository.Stored!.TokenLimit, _repository.Stored.LimitPeriod));
            Assert.Null(_repository.Stored.NewModelCodes);
        }

        /// <summary>
        /// The own key outcomes map: a model refused is 422 and a limit refused is 400, each with its catalog text.
        /// </summary>
        /// <param name="id">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AICustomerApiKeyOutcome.ModelInvalid, ErrorCodes.UnprocessableEntity, AICustomerKeyMessages.ModelNotAllowedForKey)]
        [InlineData(AICustomerApiKeyOutcome.LimitInvalid, ErrorCodes.BadRequest, AICustomerKeyMessages.LimitInvalid)]
        public async Task SaveAICustomerKeyAsync_ModelOrLimitRefused_MapsTheOutcome(int id, int code, string message)
        {
            _repository.Saved = new AICustomerApiKeySaveResult { Id = id };

            var result = await Service().SaveAICustomerKeyAsync(new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = "sk-ant-0123456789" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A platform key passes its limit and models on, and its refusals map the same way as the own key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKeyAsync_LimitAndModels_ArePassedAndRefusalsAreMapped()
        {
            var input = new AIPlatformKeyDTO { ProviderId = 2, Label = "Shared", ApiKey = "sk-ant-0123456789", TokenLimit = 900, ModelIds = [8], NewModelCodes = [" m1 ", "m2"] };

            await Service().AddAIPlatformKeyAsync(input);

            Assert.Equal((900L, AIKeyLimits.PeriodTotal), (_repository.StoredPlatform!.TokenLimit, _repository.StoredPlatform.LimitPeriod));
            Assert.Equal([8], _repository.StoredPlatform.ModelIds!);
            Assert.Equal(["m1", "m2"], _repository.StoredPlatform.NewModelCodes!);

            _repository.Saved = new AICustomerApiKeySaveResult { Id = AIPlatformKeyOutcome.ModelInvalid };
            var model = await Service().AddAIPlatformKeyAsync(input);
            _repository.Saved = new AICustomerApiKeySaveResult { Id = AIPlatformKeyOutcome.LimitInvalid };
            var limit = await Service().AddAIPlatformKeyAsync(input);

            Assert.Equal((ErrorCodes.UnprocessableEntity, AICustomerKeyMessages.ModelNotAllowedForKey), (model.StatusCode, model.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, AICustomerKeyMessages.LimitInvalid), (limit.StatusCode, limit.StatusMessage));
        }

        /// <summary>
        /// The key edit is a full replacement: the limit (none, total, monthly) and the models are passed on and 1 row answers "Updated successfully.".
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_Done_ReturnsUpdatedAndPassesTheNormalisedInput()
        {
            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, TokenLimit = 0, LimitPeriod = 2, ModelIds = [], NewModelCodes = [" x ", "y"] });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal((9, null, null), (_repository.KeyUpdateInput!.Id, _repository.KeyUpdateInput.TokenLimit, _repository.KeyUpdateInput.LimitPeriod));
            Assert.Equal(["x", "y"], _repository.KeyUpdateInput.NewModelCodes!);
        }

        /// <summary>
        /// The key edit outcomes map: no such key 404, a refused model 422, a refused limit 400.
        /// </summary>
        /// <param name="rows">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIKeyUpdateOutcome.KeyNotFound, ErrorCodes.NotFound, AICustomerKeyMessages.KeyNotFound)]
        [InlineData(AIKeyUpdateOutcome.ModelInvalid, ErrorCodes.UnprocessableEntity, AICustomerKeyMessages.ModelNotAllowedForKey)]
        [InlineData(AIKeyUpdateOutcome.LimitInvalid, ErrorCodes.BadRequest, AICustomerKeyMessages.LimitInvalid)]
        public async Task UpdateAIKeyAsync_Refused_MapsTheOutcome(int rows, int code, string message)
        {
            _repository.KeyUpdated = new AIRowsAffectedResult { RowsAffected = rows };

            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// The key edit refuses a request without a user before any data is touched, and a repository failure answers 500 and is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_NoUserOrFailure_ReturnsUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9 });
            _repository.Throws = true;
            var failed = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(1, _repository.Calls);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            Assert.Single(_logger.Entries);
        }

        /// <summary>
        /// A key that does not exist (the header read finds none) answers 404 and writes nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyAsync_NoSuchKey_ReturnsNotFoundWithoutWriting()
        {
            _repository.EditTarget = null;

            var result = await Service().UpdateAIKeyAsync(new AIKeyUpdateDTO { Id = 9, ApiKey = "sk-ant-0123456789" });

            Assert.Equal((ErrorCodes.NotFound, AICustomerKeyMessages.KeyNotFound), (result.StatusCode, result.StatusMessage));
            Assert.Null(_repository.KeyUpdateInput);
        }
    }
}
