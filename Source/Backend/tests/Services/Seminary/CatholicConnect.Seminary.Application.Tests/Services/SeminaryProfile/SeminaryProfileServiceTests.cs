namespace CatholicConnect.Seminary.Application.Tests.Services.SeminaryProfile
{
    /// <summary>
    /// Hand-written fake of ISeminaryProfileRepository: answers the configured seminary and outcome, or throws.
    /// </summary>
    public sealed class FakeSeminaryProfileRepository: ISeminaryProfileRepository
    {
        /// <summary>Gets or sets the seminary GetAsync answers.</summary>
        public SeminaryProfileResult? Seminary { get; set; }

        /// <summary>Gets or sets the outcome of UpdateAsync.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Answers Seminary, or throws.</summary>
        /// <returns>The seminary.</returns>
        public Task<SeminaryProfileResult?> GetAsync()
        {
            Calls++;
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Seminary);
        }

        /// <summary>Answers Outcome, or throws.</summary>
        /// <param name="input">The details (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateAsync(SeminaryProfileDTO input)
        {
            Calls++;
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="SeminaryProfileService"/>: no entered seminary is refused before any data is touched; the outcomes of the procedure become their messages and status codes.
    /// </summary>
    public class SeminaryProfileServiceTests
    {
        private readonly FakeSeminaryProfileRepository _repository = new();

        private SeminaryProfileService Service(UserContextData? user = null)
        {
            return new SeminaryProfileService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<SeminaryProfileService>.Instance);
        }

        [Fact]
        public async Task GetAsync_NoSeminaryEntered_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAsync_Missing_Answers404()
        {
            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetAsync_Found_AnswersTheSeminary()
        {
            _repository.Seminary = new SeminaryProfileResult { Id = 3, Name = "St. Mary", CreatedOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) };

            var result = await Service().GetAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Seminary, result.ResultData);
            Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), Assert.IsType<SeminaryProfileResult>(result.ResultData).CreatedOn);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-1, ErrorCodes.Conflict, SeminaryMessages.SeminaryNameExists)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, SeminaryMessages.StagesInvalid)]
        [InlineData(-4, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, SeminaryMessages.SeminaryReligiousOwner)]
        public async Task UpdateAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new SeminaryProfileDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().UpdateAsync(new SeminaryProfileDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
