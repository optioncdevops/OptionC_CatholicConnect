namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CongregationUser
{
    /// <summary>
    /// Hand-written fake of ICongregationUserRepository: it answers the configured outcome and records the calls.
    /// </summary>
    public sealed class FakeCongregationUserRepository: ICongregationUserRepository
    {
        /// <summary>Gets or sets the outcome of every write.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the page the list answers.</summary>
        public PagedResult<CongregationUserResult> Page { get; } = new() { Items = [new CongregationUserResult { Id = 7, Role = 1 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Answers the page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<CongregationUserResult>> GetUserListAsync(CongregationUserQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddUserAsync(CongregationUserDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateUserAsync(CongregationUserUpdateDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> DeactivateUserAsync(CongregationUserKeyDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Answers the outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<int> ResetUserPasswordAsync(CongregationUserPasswordDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="CongregationUserService"/>: every outcome of the list, add, update, deactivate and reset with its exact status and message, the anonymous refusal and
    /// the exception path.
    /// </summary>
    public class CongregationUserServiceTests
    {
        private readonly FakeCongregationUserRepository _repository = new();

        private CongregationUserService Service(UserContextData? user = null)
        {
            return new CongregationUserService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationUserService>.Instance);
        }

        [Fact]
        public async Task GetUserListAsync_SignedIn_AnswersThePage()
        {
            var result = await Service().GetUserListAsync(new CongregationUserQueryDTO { CongregationId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task EveryAction_Anonymous_Answers401WithoutTheRepository()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetUserListAsync(new CongregationUserQueryDTO()),
                await service.AddUserAsync(new CongregationUserDTO()),
                await service.UpdateUserAsync(new CongregationUserUpdateDTO()),
                await service.DeactivateUserAsync(new CongregationUserKeyDTO()),
                await service.ResetUserPasswordAsync(new CongregationUserPasswordDTO())
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_Answers500()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetUserListAsync(new CongregationUserQueryDTO()),
                await service.AddUserAsync(new CongregationUserDTO()),
                await service.UpdateUserAsync(new CongregationUserUpdateDTO()),
                await service.DeactivateUserAsync(new CongregationUserKeyDTO()),
                await service.ResetUserPasswordAsync(new CongregationUserPasswordDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }

        [Theory]
        [InlineData(55, 201, ErrorMessages.SavedSuccessfully)]
        [InlineData((int)CongregationUserOutcome.CongregationNotFound, 404, ParishAcutisMessages.CongregationNotFound)]
        [InlineData((int)CongregationUserOutcome.EmailExists, 409, CongregationUserMessages.EmailExists)]
        [InlineData((int)CongregationUserOutcome.ProvinceInvalid, 422, CongregationUserMessages.ProvinceInvalid)]
        [InlineData((int)CongregationUserOutcome.HouseInvalid, 500, ErrorMessages.SaveFailed)]
        public async Task AddUserAsync_MapsTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddUserAsync(new CongregationUserDTO { CongregationId = 3 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome > 0 ? outcome : null, result.ResultData);
        }

        [Theory]
        [InlineData((int)CongregationUserOutcome.Done, 200, ErrorMessages.UpdatedSuccessfully)]
        [InlineData((int)CongregationUserOutcome.NotFound, 404, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationUserOutcome.EmailExists, 409, CongregationUserMessages.EmailExists)]
        [InlineData((int)CongregationUserOutcome.ProvinceInvalid, 422, CongregationUserMessages.ProvinceInvalid)]
        [InlineData((int)CongregationUserOutcome.CongregationNotFound, 500, ErrorMessages.SaveFailed)]
        public async Task UpdateUserAsync_MapsTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateUserAsync(new CongregationUserUpdateDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, 200, CongregationUserMessages.UserDeactivated)]
        [InlineData(0, 404, ErrorMessages.NoRecordFound)]
        public async Task DeactivateUserAsync_MapsTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeactivateUserAsync(new CongregationUserKeyDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, 200, ParishAcutisMessages.PasswordResetSuccessful)]
        [InlineData(0, 404, ErrorMessages.NoRecordFound)]
        public async Task ResetUserPasswordAsync_MapsTheOutcome(int outcome, long status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().ResetUserPasswordAsync(new CongregationUserPasswordDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetUserListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddUserAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateUserAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().DeactivateUserAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ResetUserPasswordAsync(null!));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetUserListAsync_NullQuery_ThrowsBeforeTheRepositoryAndTheUserCheck()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service(TestUsers.Anonymous()).GetUserListAsync(null!));

            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeactivateUserAsync_UserOfAnotherCongregation_AnswersNotFoundWithoutData()
        {
            _repository.Outcome = (int)CongregationUserOutcome.NotFound;

            var result = await Service().DeactivateUserAsync(new CongregationUserKeyDTO { Id = 7, CongregationId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ResetUserPasswordAsync_UserOfAnotherCongregation_AnswersNotFoundWithoutData()
        {
            _repository.Outcome = (int)CongregationUserOutcome.NotFound;

            var result = await Service().ResetUserPasswordAsync(new CongregationUserPasswordDTO { Id = 7, CongregationId = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetUserListAsync_SignedIn_ResultDataIsThePagedResultWithItsItems()
        {
            var result = await Service().GetUserListAsync(new CongregationUserQueryDTO { CongregationId = 3 });

            var page = Assert.IsType<PagedResult<CongregationUserResult>>(result.ResultData);
            Assert.Equal(1, page.TotalCount);
            Assert.Equal(7, Assert.Single(page.Items).Id);
        }

        [Fact]
        public async Task DeactivateUserAsync_Done_ResultDataIsEmpty()
        {
            var result = await Service().DeactivateUserAsync(new CongregationUserKeyDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(result.ResultData);
        }
    }
}
