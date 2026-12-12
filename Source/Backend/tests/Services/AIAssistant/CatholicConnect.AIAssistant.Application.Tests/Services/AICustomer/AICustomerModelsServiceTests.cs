namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomer
{
    /// <summary>
    /// Tests for the models of a customer in <see cref="AICustomerService"/> (owner decision 2026-12-08: staff choose the models and the default model of a customer, an empty choice is "all"): the new refusals of the
    /// add and the update with their exact status code and message (an unknown or inactive model, a model of another provider, a default outside the choice), the models passed on to the repository, the detail that
    /// carries them and the picker list.
    /// </summary>
    public class AICustomerModelsServiceTests
    {
        private readonly FakeAICustomerRepository _repository = new();

        private AICustomerService Service(UserContextData? user = null)
        {
            return new AICustomerService(_repository, user ?? TestUsers.SignedIn(), NullLogger<AICustomerService>.Instance);
        }

        /// <summary>
        /// The add passes the models and the default on to the repository as they are and answers 201; the update does the same and answers 200 "Updated successfully.".
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAndUpdate_PassTheModelsOn()
        {
            var add = new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese, DioceseId = 1, ModelIds = [3, 4], DefaultModelId = 4 };
            var update = new AICustomerUpdateDTO { Id = 1, ModelIds = [], DefaultModelId = null };

            var added = await Service().AddAICustomerAsync(add);
            Assert.Same(add, _repository.ReceivedArgument);
            var updated = await Service().UpdateAICustomerAsync(update);

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (added.StatusCode, added.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (updated.StatusCode, updated.StatusMessage));
            Assert.Same(update, _repository.ReceivedArgument);
            Assert.Empty(update.ModelIds);
        }

        /// <summary>
        /// Each model refusal of the add maps to 422 with its sentence-case message and returns no id: unknown or inactive (-4), default outside the choice (-6); the retired -5 (another provider) is no longer answered.
        /// </summary>
        /// <param name="outcome">The negative id of the procedure.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AICustomerOutcome.AddModelInvalid, AICustomerMessages.ModelNotActive)]
        [InlineData(AICustomerOutcome.AddDefaultModelInvalid, AICustomerMessages.DefaultModelInvalid)]
        public async Task AddAICustomerAsync_ModelRefused_ReturnsUnprocessableEntity(int outcome, string message)
        {
            _repository.Saved = new AICustomerSaveResult { Id = outcome };

            var result = await Service().AddAICustomerAsync(new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese, DioceseId = 1, ModelIds = [9] });

            Assert.Equal((ErrorCodes.UnprocessableEntity, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// Each model refusal of the update maps to 422 with its message: unknown or inactive (-2), a provider the customer has no usable key for (-3), default outside the choice (-4); 0 is 404 (the retired -1 is no longer answered).
        /// </summary>
        /// <param name="rows">The rows affected the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AICustomerOutcome.UpdateModelInvalid, ErrorCodes.UnprocessableEntity, AICustomerMessages.ModelNotActive)]
        [InlineData(AICustomerOutcome.UpdateModelWrongProvider, ErrorCodes.UnprocessableEntity, AICustomerMessages.ModelWrongProvider)]
        [InlineData(AICustomerOutcome.UpdateDefaultModelInvalid, ErrorCodes.UnprocessableEntity, AICustomerMessages.DefaultModelInvalid)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UpdateAICustomerAsync_Refused_MapsTheOutcome(int rows, int code, string message)
        {
            _repository.Updated = new AICustomerUpdateResult { RowsAffected = rows };

            var result = await Service().UpdateAICustomerAsync(new AICustomerUpdateDTO { Id = 1, ModelIds = [9] });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// The detail carries the models of the account (empty = all) as the repository read them.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerByIdAsync_ReturnsTheModels()
        {
            _repository.Detail = new AICustomerDetailResult
            {
                Account = new AICustomerAccountResult { Id = 1 },
                Models = [new AICustomerModelResult { ModelId = 3, DisplayName = "Small model", SizeTier = 1, IsDefault = true, IsStale = false }]
            };

            var result = await Service().GetAICustomerByIdAsync(new AICustomerKeyDTO { Id = 1 });

            var detail = Assert.IsType<AICustomerDetailResult>(result.ResultData);
            var model = Assert.Single(detail.Models);
            Assert.Equal((3, "Small model", 1, true, false), (model.ModelId, model.DisplayName, model.SizeTier, model.IsDefault, model.IsStale));
        }

        /// <summary>
        /// The picker list answers 200 with the options and passes the query on unchanged; no user is 401; a repository failure is 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAccountModelOptionListAsync_ReturnsTheOptions()
        {
            var query = new AIAccountModelOptionQueryDTO { ProviderId = 1 };

            var result = await Service().GetAIAccountModelOptionListAsync(query);
            var anonymous = await Service(TestUsers.Anonymous()).GetAIAccountModelOptionListAsync(query);
            _repository.Throws = true;
            var failed = await Service().GetAIAccountModelOptionListAsync(query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.ModelOptions, result.ResultData);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAIAccountModelOptionListAsync(null!));
        }
    }
}