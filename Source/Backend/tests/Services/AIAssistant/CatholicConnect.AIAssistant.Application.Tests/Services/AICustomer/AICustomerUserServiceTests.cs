namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomer
{
    /// <summary>
    /// Tests for <see cref="AICustomerUserService"/>: the candidate list, replacing the allowed set and allowing or stopping one user, with their status codes and messages.
    /// </summary>
    public class AICustomerUserServiceTests
    {
        private readonly FakeAICustomerUserRepository _repository = new();
        private readonly FakeAICustomerRepository _customers = new() { Detail = new AICustomerDetailResult { Account = new AICustomerAccountResult { Id = 5 } } };

        private AICustomerUserService Service(UserContextData? user = null)
        {
            return new AICustomerUserService(_repository, _customers, user ?? TestUsers.SignedIn(), NullLogger<AICustomerUserService>.Instance);
        }

        /// <summary>
        /// The list returns the page of the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerUserListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<AICustomerUserResult> { Items = [new AICustomerUserResult { UserId = 111, FullName = "Pat Anne" }], TotalCount = 1 };
            var query = new AICustomerUserQueryDTO { AccountId = 5 };

            var result = await Service().GetAICustomerUserListAsync(query);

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
        public async Task GetAICustomerUserListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetAICustomerUserListAsync(new AICustomerUserQueryDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerUserListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAICustomerUserListAsync(new AICustomerUserQueryDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// Replacing the set on an existing account answers 200 with the number of changes.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerUsersAsync_ExistingAccount_ReturnsSuccessWithTheCount()
        {
            _repository.Updated = new AICustomerUpdateResult { RowsAffected = 3 };

            var result = await Service().SaveAICustomerUsersAsync(new AICustomerUserSetDTO { AccountId = 5, UserIds = [111, 112] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(3, result.ResultData);
        }

        /// <summary>
        /// An account that does not exist answers 404 and the set is not written.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerUsersAsync_MissingAccount_ReturnsNotFoundWithoutWriting()
        {
            _customers.Detail = null;

            var result = await Service().SaveAICustomerUsersAsync(new AICustomerUserSetDTO { AccountId = 99, UserIds = [111] });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A request without a user writes nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerUsersAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).SaveAICustomerUsersAsync(new AICustomerUserSetDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(0, _customers.Calls);
        }

        /// <summary>
        /// A repository failure while saving the set answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerUsersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveAICustomerUsersAsync(new AICustomerUserSetDTO { AccountId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// Allowing one user inside the scope answers 200.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerUserAsync_InScope_ReturnsSuccess()
        {
            var result = await Service().UpdateAICustomerUserAsync(new AICustomerUserDTO { AccountId = 5, UserId = 111, IsAllowed = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        /// <summary>
        /// A user outside the customer's scope (or an unknown account) changes no row and answers 404 with the scope message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerUserAsync_OutsideScope_ReturnsNotFound()
        {
            _repository.Updated = new AICustomerUpdateResult { RowsAffected = 0 };

            var result = await Service().UpdateAICustomerUserAsync(new AICustomerUserDTO { AccountId = 5, UserId = 211, IsAllowed = true });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(AICustomerMessages.UserNotInScope, result.StatusMessage);
        }

        /// <summary>
        /// A request without a user changes nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerUserAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateAICustomerUserAsync(new AICustomerUserDTO { AccountId = 5, UserId = 111 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure while updating one user answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerUserAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateAICustomerUserAsync(new AICustomerUserDTO { AccountId = 5, UserId = 111 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
