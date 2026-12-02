namespace CatholicConnect.Event.Application.Tests.Services.OrganizationProfile
{
    /// <summary>
    /// Tests for <see cref="OrganizationProfileService"/>: every outcome of the get, options and save operations with its exact status code and message, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class OrganizationProfileServiceTests
    {
        private readonly FakeOrganizationProfileRepository _repository = new();

        private OrganizationProfileService Service(UserContextData? user = null)
        {
            return new OrganizationProfileService(_repository, user ?? TestUsers.SignedIn(), NullLogger<OrganizationProfileService>.Instance);
        }

        [Fact]
        public async Task GetOrganizationProfileAsync_Found_ReturnsSuccessWithTheProfile()
        {
            _repository.Row = new OrganizationProfileResult { OrganizationName = "Org", IsPrefilled = true };

            var result = await Service().GetOrganizationProfileAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
        }

        [Fact]
        public async Task GetOrganizationProfileAsync_ParishGone_ReturnsNotFound()
        {
            var result = await Service().GetOrganizationProfileAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizationProfileAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationProfileAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationProfileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationProfileAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOrganizationProfileOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            var query = new OrganizationProfileOptionsQueryDTO { CountryId = 1 };

            var result = await Service().GetOrganizationProfileOptionsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetOrganizationProfileOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOrganizationProfileOptionsAsync(new OrganizationProfileOptionsQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOrganizationProfileOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOrganizationProfileOptionsAsync(new OrganizationProfileOptionsQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveOrganizationProfileAsync_Done_ReturnsSuccessWithSavedSuccessfully()
        {
            var input = new OrganizationProfileDTO { OrganizationName = "Org" };

            var result = await Service().SaveOrganizationProfileAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(OrganizationProfileSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, EventMessages.OrganizationStateNotInCountry)]
        [InlineData(OrganizationProfileSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, EventMessages.OrganizationStateRequired)]
        [InlineData(OrganizationProfileSaveStatus.CountryInvalid, ErrorCodes.UnprocessableEntity, EventMessages.CountryIdInvalid)]
        [InlineData(OrganizationProfileSaveStatus.IndustryInvalid, ErrorCodes.UnprocessableEntity, EventMessages.OrganizationIndustryInvalid)]
        [InlineData(OrganizationProfileSaveStatus.BusinessTypeInvalid, ErrorCodes.UnprocessableEntity, EventMessages.OrganizationBusinessTypeInvalid)]
        [InlineData(OrganizationProfileSaveStatus.CurrencyInvalid, ErrorCodes.UnprocessableEntity, EventMessages.CurrencyInvalid)]
        [InlineData(OrganizationProfileSaveStatus.ZipInvalid, ErrorCodes.UnprocessableEntity, EventMessages.OrganizationZipInvalid)]
        [InlineData(OrganizationProfileSaveStatus.ZipNotInState, ErrorCodes.UnprocessableEntity, EventMessages.OrganizationZipNotInState)]
        public async Task SaveOrganizationProfileAsync_Outcome_MapsTheStatusAndMessage(OrganizationProfileSaveStatus status, int code, string message)
        {
            _repository.Outcome = new OrganizationProfileSaveResult { Result = (int)status };

            var result = await Service().SaveOrganizationProfileAsync(new OrganizationProfileDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveOrganizationProfileAsync_UnknownCode_ReturnsInternalServerErrorWithSaveFailed()
        {
            _repository.Outcome = new OrganizationProfileSaveResult { Result = 0 };

            var result = await Service().SaveOrganizationProfileAsync(new OrganizationProfileDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task SaveOrganizationProfileAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SaveOrganizationProfileAsync(new OrganizationProfileDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SaveOrganizationProfileAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveOrganizationProfileAsync(new OrganizationProfileDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
