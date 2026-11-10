namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Lookup
{
    /// <summary>
    /// Tests for <see cref="LookupService"/>: the country and state lists, the signed-in check and the exception path.
    /// </summary>
    public class LookupServiceTests
    {
        private readonly FakeLookupRepository _repository = new();

        private LookupService Service(UserContextData? user = null)
        {
            return new LookupService(_repository, user ?? TestUsers.SignedIn(), NullLogger<LookupService>.Instance);
        }

        [Fact]
        public async Task GetCountryListAsync_Countries_ReturnsSuccessWithTheList()
        {
            _repository.Countries = [new CountryResult { CountryId = 1, CountryName = "United States", HasStates = true }];

            var result = await Service().GetCountryListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Countries, result.ResultData);
        }

        [Fact]
        public async Task GetCountryListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCountryListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetCountryListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCountryListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetStateListAsync_States_ReturnsSuccessAndAsksForTheCountry()
        {
            _repository.States = [new StateResult { StateId = 5, StateName = "California" }];

            var result = await Service().GetStateListAsync(1);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.States, result.ResultData);
            Assert.Equal(1, _repository.RequestedCountryId);
        }

        [Fact]
        public async Task GetStateListAsync_CountryWithoutStates_ReturnsSuccessWithAnEmptyList()
        {
            var result = await Service().GetStateListAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<StateResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetStateListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetStateListAsync(1);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetStateListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetStateListAsync(1);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
