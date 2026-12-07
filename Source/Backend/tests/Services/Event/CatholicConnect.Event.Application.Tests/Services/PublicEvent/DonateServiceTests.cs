namespace CatholicConnect.Event.Application.Tests.Services.PublicEvent
{
    /// <summary>
    /// Tests for <see cref="PublicEventService.DonateAsync"/> (Donate Now, script 141): the pledge is recorded and answered with the new id, every refusal of the procedure
    /// maps to its exact status code and message, the exception path, and nothing personal reaches the log.
    /// </summary>
    public class DonateServiceTests
    {
        private readonly FakePublicEventRepository _repository = new();
        private readonly FakeSupportDataRepository _supportData = new();
        private readonly FakeFileHandler _files = new();

        private PublicEventService Service()
        {
            return new PublicEventService(_repository, _supportData, _files, new FakePublicLinkProtector(), NullLogger<PublicEventService>.Instance);
        }

        private static PledgeDTO Pledge()
        {
            return new PledgeDTO { EventId = 5, FirstName = "Ann", LastName = "Test", Email = "ann@example.com", Amount = 25m, Message = "God bless" };
        }

        [Fact]
        public async Task DonateAsync_PledgeRecorded_ReturnsCreatedWithTheNewId()
        {
            _repository.PledgeOutcome = new ContentSaveResult { Result = 7 };
            var input = Pledge();

            var result = await Service().DonateAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.PledgeRecorded, result.StatusMessage);
            Assert.Equal(7, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IPublicEventRepository.AddPledgeAsync)], _repository.CallNames);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DonationsDisabled)]
        [InlineData(-11, ErrorCodes.Conflict, EventMessages.PledgeNotFundRaising)]
        [InlineData(-12, ErrorCodes.Conflict, EventMessages.PledgeTooSoon)]
        [InlineData(-13, ErrorCodes.Conflict, EventMessages.PledgeTooMany)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task DonateAsync_Outcome_ReturnsTheMappedAnswerAndNoData(int outcome, long statusCode, string message)
        {
            _repository.PledgeOutcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DonateAsync(Pledge());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task DonateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DonateAsync(Pledge());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void LogMessage_HoldsNoPersonalData()
        {
            Assert.DoesNotContain("Email", EventLogMessages.PledgeFailed, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Name", EventLogMessages.PledgeFailed, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Message", EventLogMessages.PledgeFailed, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("{EventId}", EventLogMessages.PledgeFailed, StringComparison.Ordinal);
        }
    }
}
