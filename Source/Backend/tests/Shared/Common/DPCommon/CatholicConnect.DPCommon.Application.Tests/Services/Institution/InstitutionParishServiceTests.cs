namespace CatholicConnect.DPCommon.Application.Tests.Services.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionParishService"/>: every outcome of the list, the add, the end and the delete with its exact status code and message, the refusal of
    /// a request without a user or without a diocese and a congregation, the acceptance of a congregation-only user (phase IN1), and the exception path.
    /// </summary>
    public class InstitutionParishServiceTests
    {
        private readonly FakeInstitutionParishRepository _repository = new();

        private InstitutionParishService Service(UserContextData? user = null)
        {
            return new InstitutionParishService(_repository, user ?? TestUsers.SignedIn(), NullLogger<InstitutionParishService>.Instance);
        }

        private static async Task<ResultArgs[]> CallEveryMethodAsync(InstitutionParishService service)
        {
            return
            [
                await service.GetListAsync(4),
                await service.AddAsync(new InstitutionParishDTO { InstitutionId = 4, ParishId = 7 }),
                await service.EndAsync(new InstitutionParishEndDTO { Id = 9 }),
                await service.DeleteAsync(9)
            ];
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var results = await CallEveryMethodAsync(Service(TestUsers.Anonymous()));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_NeitherDioceseNorCongregation_ReturnsUnAuthorizedWithoutReadingData()
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = 7, DioceseId = 0, CongregationId = 0 }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_CongregationOnlyUser_IsAcceptedAndReadsData()
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = 7, DioceseId = 0, CongregationId = 3 }));

            Assert.All(results, result => Assert.NotEqual(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(results.Length, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var results = await CallEveryMethodAsync(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().EndAsync(null!));
        }

        [Fact]
        public async Task GetListAsync_ReturnsSuccessWithTheLinks()
        {
            var result = await Service().GetListAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Links, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = 9;

            var result = await Service().AddAsync(new InstitutionParishDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
        }

        [Theory]
        [InlineData(InstitutionParishOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(InstitutionParishOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned)]
        [InlineData(InstitutionParishOutcome.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionParishInvalid)]
        [InlineData(InstitutionParishOutcome.OwnerParish, ErrorCodes.UnprocessableEntity, DPCommonMessages.SupportingParishIsOwner)]
        [InlineData(InstitutionParishOutcome.LinkExists, ErrorCodes.Conflict, DPCommonMessages.SupportingParishExists)]
        public async Task AddAsync_Refusal_MapsToItsStatusAndMessage(InstitutionParishOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().AddAsync(new InstitutionParishDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstitutionParishOutcome.Done, ErrorCodes.Success, DPCommonMessages.SupportEnded)]
        [InlineData(InstitutionParishOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.SupportEndedBeforeStarted)]
        [InlineData(InstitutionParishOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task EndAsync_Outcome_MapsToItsStatusAndMessage(InstitutionParishOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().EndAsync(new InstitutionParishEndDTO { Id = 9 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstitutionParishOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(InstitutionParishOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned)]
        public async Task DeleteAsync_Outcome_MapsToItsStatusAndMessage(InstitutionParishOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteAsync(9);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
