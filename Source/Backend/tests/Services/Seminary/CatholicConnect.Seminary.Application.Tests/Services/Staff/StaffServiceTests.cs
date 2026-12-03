namespace CatholicConnect.Seminary.Application.Tests.Services.Staff
{
    /// <summary>
    /// Hand-written fake of IStaffRepository: answers the configured outcome and rows, or throws, and records the calls.
    /// </summary>
    public sealed class FakeStaffRepository: IStaffRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the staff member GetByIdAsync answers.</summary>
        public StaffResult? Staff { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Answers an empty page, or throws.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<StaffListResult>> GetListAsync(StaffQueryDTO query)
        {
            Calls.Add(nameof(GetListAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new PagedResult<StaffListResult>());
        }

        /// <summary>Answers Staff.</summary>
        /// <param name="id">The staff member (ignored).</param>
        /// <returns>The configured staff member.</returns>
        public Task<StaffResult?> GetByIdAsync(int id)
        {
            Calls.Add(nameof(GetByIdAsync));
            return Task.FromResult(Staff);
        }

        /// <summary>Answers no rows.</summary>
        /// <returns>No rows.</returns>
        public Task<List<UserRightResult>> GetRightsAsync()
        {
            Calls.Add(nameof(GetRightsAsync));
            return Task.FromResult(new List<UserRightResult>());
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The staff member (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddAsync(StaffDTO input)
        {
            Calls.Add(nameof(AddAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The staff member (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateAsync(StaffUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="id">The staff member (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> EndAccessAsync(int id)
        {
            Calls.Add(nameof(EndAccessAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The rows (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveRightsAsync(UserRightsDTO input)
        {
            Calls.Add(nameof(SaveRightsAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The password (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SetPasswordAsync(StaffPasswordDTO input)
        {
            Calls.Add(nameof(SetPasswordAsync));
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="StaffService"/>: no entered seminary is refused before any data is touched; the outcomes of the procedure (already staff, password needed, own group,
    /// Administrator protected, own access, not found) become their messages and status codes; an add answers Created with the new id.
    /// </summary>
    public class StaffServiceTests
    {
        private readonly FakeStaffRepository _repository = new();

        private StaffService Service(UserContextData? user = null)
        {
            return new StaffService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<StaffService>.Instance);
        }

        [Fact]
        public async Task AddAsync_NoSeminaryEntered_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).AddAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AddAsync_Added_Answers201WithTheId()
        {
            _repository.Outcome = 88;

            var result = await Service().AddAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(88, result.ResultData);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, SeminaryMessages.StaffExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffPasswordRequired)]
        public async Task AddAsync_RuleOutcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(new StaffDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().AddAsync(new StaffDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffOwnGroup)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffAdministratorProtected)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UpdateAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new StaffUpdateDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, SeminaryMessages.AccessEnded)]
        [InlineData(-4, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffAdministratorProtected)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, SeminaryMessages.StaffOwnAccess)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task EndAccessAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().EndAccessAsync(new StaffIdDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveRightsAsync_Saved_Answers200Saved()
        {
            var result = await Service().SaveRightsAsync(new UserRightsDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetPasswordAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SetPasswordAsync(new StaffPasswordDTO { Id = 5, Password = "Secret!12" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_OtherSeminary_Answers404()
        {
            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetListAsync(new StaffQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRightsAsync_AnswersTheRows()
        {
            var result = await Service().GetRightsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<List<UserRightResult>>(result.ResultData);
        }
    }
}
