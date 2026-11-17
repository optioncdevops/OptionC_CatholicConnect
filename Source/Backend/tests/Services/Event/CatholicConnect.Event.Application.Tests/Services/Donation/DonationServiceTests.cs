namespace CatholicConnect.Event.Application.Tests.Services.Donation
{
    /// <summary>
    /// Tests for <see cref="DonationService"/>: every outcome of every method to its exact status code and message (decision P8-4), the unauthenticated refusal and the
    /// exception path.
    /// </summary>
    public class DonationServiceTests
    {
        private readonly FakeDonationRepository _repository = new();

        private DonationService Service(UserContextData? user = null)
        {
            return new DonationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<DonationService>.Instance);
        }

        private static DonationDTO Donation()
        {
            return new DonationDTO { Name = "Mary Jones", PaymentTypeId = 5, Amount = 25.50m, DonationDate = "2026-11-01" };
        }

        [Fact]
        public async Task GetDonationListAsync_EventOfTheParish_ReturnsThePage()
        {
            _repository.Page = new DonationPage { EventName = "Retreat", TotalAmount = 40m, Items = [new DonationResult { Id = 4 }] };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetDonationListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetDonationListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetDonationListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDonationListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDonationListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetDonationListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDonationListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetDonationByIdAsync_BlankForm_ReturnsTheFormWithoutADonation()
        {
            _repository.Form = new DonationFormResult { PaymentTypes = [new EventLookupResult { Id = 1, Name = "Cash" }] };

            var result = await Service().GetDonationByIdAsync(3, 0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
            Assert.Equal((3, 0), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetDonationByIdAsync_DonationFound_ReturnsTheForm()
        {
            _repository.Form = new DonationFormResult { Donation = new DonationResult { Id = 4 } };

            var result = await Service().GetDonationByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
        }

        [Fact]
        public async Task GetDonationByIdAsync_DonationNotOfTheEvent_ReturnsNotFound()
        {
            _repository.Form = new DonationFormResult { Donation = null };

            var result = await Service().GetDonationByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDonationByIdAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetDonationByIdAsync(3, 0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetDonationByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDonationByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddDonationAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };
            var input = Donation();

            var result = await Service().AddDonationAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.DonationPaymentTypeInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.DonationDateInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DonationsDisabled)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddDonationAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddDonationAsync(3, Donation());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddDonationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddDonationAsync(3, Donation());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddDonationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddDonationAsync(3, Donation());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.DonationPaymentTypeInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.DonationDateInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DonationsDisabled)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateDonationAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateDonationAsync(3, 4, Donation());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateDonationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateDonationAsync(3, 4, Donation());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateDonationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateDonationAsync(3, 4, Donation());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DonationsDisabled)]
        [InlineData(-5, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteDonationAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteDonationAsync(3, 4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteDonationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteDonationAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteDonationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteDonationAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
