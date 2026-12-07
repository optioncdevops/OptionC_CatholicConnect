namespace CatholicConnect.DPCommon.Application.Tests.Services.OwnerSeminary
{
    /// <summary>
    /// Hand-written fake of IOwnerSeminaryRepository for the OwnerSeminaryService tests: answers the configured outcome and records the calls.
    /// </summary>
    public sealed class FakeOwnerSeminaryRepository: IOwnerSeminaryRepository
    {
        /// <summary>Gets or sets the outcome of AddAsync, UpdateAsync and SetStatusAsync.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the seminary GetByIdAsync answers.</summary>
        public OwnerSeminaryResult? Seminary { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Answers an empty page, or throws.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<OwnerSeminaryListResult>> GetListAsync(OwnerSeminaryQueryDTO query)
        {
            Calls.Add(nameof(GetListAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new PagedResult<OwnerSeminaryListResult>());
        }

        /// <summary>Answers Seminary.</summary>
        /// <param name="id">The seminary (ignored).</param>
        /// <returns>The configured seminary.</returns>
        public Task<OwnerSeminaryResult?> GetByIdAsync(int id)
        {
            Calls.Add(nameof(GetByIdAsync));
            return Task.FromResult(Seminary);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<OwnerSeminaryOptionsResult> GetOptionsAsync()
        {
            Calls.Add(nameof(GetOptionsAsync));
            return Task.FromResult(new OwnerSeminaryOptionsResult());
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The form (ignored).</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(OwnerSeminaryDTO input)
        {
            Calls.Add(nameof(AddAsync));
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The form (ignored).</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(OwnerSeminaryUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAsync));
            return Task.FromResult(Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The status (ignored).</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> SetStatusAsync(OwnerSeminaryStatusDTO input)
        {
            Calls.Add(nameof(SetStatusAsync));
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="OwnerSeminaryService"/>: a caller of neither a diocese nor a congregation is refused before any data is touched; the procedure outcomes become the
    /// catalog messages with their status codes (name, Administrator e-mail, stages, not found); success answers Created / Success with the standard texts; a failure answers 500.
    /// </summary>
    public class OwnerSeminaryServiceTests
    {
        private readonly FakeOwnerSeminaryRepository _repository = new();

        private OwnerSeminaryService Service(UserContextData? user = null)
        {
            return new OwnerSeminaryService(_repository, user ?? new UserContextData { UserId = 7, DioceseId = 3 }, NullLogger<OwnerSeminaryService>.Instance);
        }

        [Fact]
        public async Task AddAsync_NoOwner_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 7 }).AddAsync(new OwnerSeminaryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AddAsync_CongregationCaller_IsAccepted()
        {
            _repository.Outcome = 12;

            var result = await Service(new UserContextData { UserId = 7, CongregationId = 9, ProvinceId = 2, PortalRole = 1 }).AddAsync(new OwnerSeminaryDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, DPCommonMessages.SeminaryNameExists)]
        [InlineData(-2, ErrorCodes.Conflict, DPCommonMessages.SeminaryAdminEmailExists)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, DPCommonMessages.SeminaryStagesInvalid)]
        public async Task AddAsync_RuleOutcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(new OwnerSeminaryDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().AddAsync(new OwnerSeminaryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-1, ErrorCodes.Conflict, DPCommonMessages.SeminaryNameExists)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, DPCommonMessages.SeminaryStagesInvalid)]
        [InlineData(-4, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task UpdateAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new OwnerSeminaryUpdateDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-4, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task SetStatusAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SetStatusAsync(new OwnerSeminaryStatusDTO { Id = 5, IsActive = false });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_NotTheCallers_Answers404()
        {
            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Found_AnswersTheSeminary()
        {
            _repository.Seminary = new OwnerSeminaryResult { Id = 5, Name = "St. Mary Seminary", CreatedOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), StageIds = [1, 2] };

            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Seminary, result.ResultData);
            Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), Assert.IsType<OwnerSeminaryResult>(result.ResultData).CreatedOn);
        }

        [Fact]
        public async Task GetOptionsAsync_Owner_AnswersTheLists()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<OwnerSeminaryOptionsResult>(result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoOwner_Answers401()
        {
            var result = await Service(new UserContextData()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetListAsync_NoOwner_Answers401()
        {
            var result = await Service(new UserContextData()).GetListAsync(new OwnerSeminaryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetListAsync(new OwnerSeminaryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
