namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomer
{
    /// <summary>
    /// Tests for <see cref="AICustomerService"/>: every outcome of the list, read, add and update operations with its exact status code and message, the unauthenticated
    /// refusal and the exception path.
    /// </summary>
    public class AICustomerServiceTests
    {
        private readonly FakeAICustomerRepository _repository = new();

        private AICustomerService Service(UserContextData? user = null)
        {
            return new AICustomerService(_repository, user ?? TestUsers.SignedIn(), NullLogger<AICustomerService>.Instance);
        }

        /// <summary>
        /// The list returns the page of the repository and passes the query on unchanged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<AICustomerItemResult> { Items = [new AICustomerItemResult { Id = 1, TenantName = "Diocese One" }], TotalCount = 1 };
            var query = new AICustomerQueryDTO { SortBy = "TenantName" };

            var result = await Service().GetAICustomerListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>
        /// A request without a user is refused before any data is read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetAICustomerListAsync(new AICustomerQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and no exception text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAICustomerListAsync(new AICustomerQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain("fake failure", result.StatusMessage, StringComparison.Ordinal);
        }

        /// <summary>
        /// An existing customer is returned.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerByIdAsync_Found_ReturnsSuccessWithTheCustomer()
        {
            _repository.Detail = new AICustomerDetailResult { Account = new AICustomerAccountResult { Id = 5 } };

            var result = await Service().GetAICustomerByIdAsync(new AICustomerKeyDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        /// <summary>
        /// A customer that does not exist answers 404 with the standard message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetAICustomerByIdAsync(new AICustomerKeyDTO { Id = 5 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A new customer is created and its id returned.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAICustomerAsync_New_ReturnsCreatedWithTheId()
        {
            _repository.Saved = new AICustomerSaveResult { Id = 42 };

            var result = await Service().AddAICustomerAsync(new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese, DioceseId = 1 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        /// <summary>
        /// A diocese or parish that already has an account (the procedure answers -3 inside its transaction) answers 409 with no id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAICustomerAsync_AlreadyExists_ReturnsConflict()
        {
            _repository.Saved = new AICustomerSaveResult { Id = AICustomerOutcome.AddAlreadyExists };

            var result = await Service().AddAICustomerAsync(new AICustomerDTO { TenantType = AIAssistantTenantType.Parish, ParishId = 11 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(AICustomerMessages.AlreadyExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A platform key that is not a platform key (the procedure answers -2) is a 400 with the key message and no id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAICustomerAsync_InvalidPlatformKey_ReturnsBadRequest()
        {
            _repository.Saved = new AICustomerSaveResult { Id = AICustomerOutcome.AddPlatformKeyInvalid };

            var result = await Service().AddAICustomerAsync(new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese, DioceseId = 1, PlatformCredentialId = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(AICustomerMessages.PlatformCredentialInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A platform key that is not a platform key (the procedure answers -1) is a 400 with the key message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerAsync_InvalidPlatformKey_ReturnsBadRequest()
        {
            _repository.Updated = new AICustomerUpdateResult { RowsAffected = AICustomerOutcome.UpdatePlatformKeyInvalid };

            var result = await Service().UpdateAICustomerAsync(new AICustomerUpdateDTO { Id = 5, PlatformCredentialId = 5 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(AICustomerMessages.PlatformCredentialInvalid, result.StatusMessage);
        }

        /// <summary>
        /// A diocese or parish that does not exist (the procedure answers -1) is a 404 with no id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAICustomerAsync_UnknownCustomer_ReturnsNotFound()
        {
            _repository.Saved = new AICustomerSaveResult { Id = -1 };

            var result = await Service().AddAICustomerAsync(new AICustomerDTO { TenantType = AIAssistantTenantType.Parish, ParishId = 999 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(AICustomerMessages.CustomerNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A request without a user adds nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAICustomerAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).AddAICustomerAsync(new AICustomerDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure while adding answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAICustomerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddAICustomerAsync(new AICustomerDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// An update that changes a row answers 200 with the standard message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerAsync_Changed_ReturnsSuccess()
        {
            var result = await Service().UpdateAICustomerAsync(new AICustomerUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        /// <summary>
        /// An update of an account that does not exist answers 404.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerAsync_NoRowChanged_ReturnsNotFound()
        {
            _repository.Updated = new AICustomerUpdateResult { RowsAffected = 0 };

            var result = await Service().UpdateAICustomerAsync(new AICustomerUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>
        /// A request without a user updates nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateAICustomerAsync(new AICustomerUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure while updating answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAICustomerAsync(new AICustomerUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
