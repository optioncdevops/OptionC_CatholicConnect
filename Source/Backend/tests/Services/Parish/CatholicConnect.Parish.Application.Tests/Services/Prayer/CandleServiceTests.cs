namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="CandleService"/>: UnAuthorized without a user, InternalServerError (logged) when the repository throws, and the outcomes of the procedure mapped to 201 and 409.
    /// </summary>
    public class CandleServiceTests
    {
        private readonly FakePrayerDayRepository _repository = new();
        private readonly RecordingLogger<CandleService> _logger = new();

        /// <summary>Without a user the service answers UnAuthorized and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Light_WithoutAUser_AnswersUnAuthorized()
        {
            var result = await new CandleService(_repository, TestUsers.Anonymous(), _logger).LightAsync(new CandleDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A repository failure answers 500 and is logged once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Light_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await new CandleService(_repository, TestUsers.SignedIn(), _logger).LightAsync(new CandleDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The outcomes map to 201 with the lit message and 409 with the burning message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)CandleOutcome.Lit, ErrorCodes.Created, ParishMessages.CandleLit)]
        [InlineData((int)CandleOutcome.Blocked, ErrorCodes.Conflict, ParishMessages.CandleAlreadyBurning)]
        public async Task Light_MapsTheOutcomes(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await new CandleService(_repository, TestUsers.SignedIn(), _logger).LightAsync(new CandleDTO { Intention = "Peace" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
