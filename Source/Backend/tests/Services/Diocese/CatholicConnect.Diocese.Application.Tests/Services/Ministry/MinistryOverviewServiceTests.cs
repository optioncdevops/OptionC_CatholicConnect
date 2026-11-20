namespace CatholicConnect.Diocese.Application.Tests.Services.Ministry
{
    /// <summary>
    /// Tests for MinistryService.GetAllMinistryListAsync (the "Ministries" page): the page with its status and message, no user, a failure.
    /// </summary>
    public class MinistryOverviewServiceTests
    {
        private readonly FakeMinistryRepository _repository = new();

        private MinistryService Service(UserContextData? user = null)
        {
            return new MinistryService(_repository, user ?? TestUsers.SignedIn(), NullLogger<MinistryService>.Instance);
        }

        [Fact]
        public async Task GetAllMinistryListAsync_SignedIn_ReturnsThePageAndPassesTheQuery()
        {
            var query = new MinistryOverviewQueryDTO { Kind = 3, PageNumber = 2, PageSize = 25, Search = "St" };

            var result = await Service().GetAllMinistryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<PagedResult<MinistryOverviewResult>>(result.ResultData).PageNumber);
            Assert.Same(query, _repository.LastOverviewQuery);
        }

        [Fact]
        public async Task GetAllMinistryListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetAllMinistryListAsync(new MinistryOverviewQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetAllMinistryListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAllMinistryListAsync(new MinistryOverviewQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetAllMinistryListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAllMinistryListAsync(null!));
        }
    }
}
