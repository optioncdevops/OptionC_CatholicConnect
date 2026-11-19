namespace CatholicConnect.Event.Application.Tests.Services.Donation
{
    /// <summary>
    /// Tests for the pledge methods of <see cref="DonationService"/> (script 141, the organiser's Pledges tab): the page, the not-found and unauthenticated answers, every outcome
    /// of the delete to its exact status code and message, and the exception paths.
    /// </summary>
    public class PledgeServiceTests
    {
        private readonly FakeDonationRepository _repository = new();

        private DonationService Service(UserContextData? user = null)
        {
            return new DonationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<DonationService>.Instance);
        }

        [Fact]
        public async Task GetPledgeListAsync_EventOfTheParish_ReturnsThePage()
        {
            _repository.PledgePage = new PledgePage { EventName = "Retreat", TotalAmount = 75m, Items = [new PledgeResult { Id = 4 }] };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetPledgeListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.PledgePage, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetPledgeListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.PledgePage = null;

            var result = await Service().GetPledgeListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPledgeListAsync_NoUser_ReturnsUnAuthorizedWithoutCallingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).GetPledgeListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetPledgeListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetPledgeListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DonationsDisabled)]
        [InlineData(-12, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeletePledgeAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeletePledgeAsync(3, 4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeletePledgeAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeletePledgeAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeletePledgeAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeletePledgeAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
