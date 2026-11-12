namespace CatholicConnect.Parish.Application.Tests.Services.ChurchProfile
{
    /// <summary>
    /// Tests for <see cref="ChurchProfileService"/>: the diocese and vicariate reads with their exact status code and message, the empty vicariate, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class ChurchProfileServiceTests
    {
        private readonly FakeChurchProfileRepository _repository = new();

        private ChurchProfileService Service(UserContextData? user = null)
        {
            return new ChurchProfileService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ChurchProfileService>.Instance);
        }

        [Fact]
        public async Task GetDioceseAsync_Found_ReturnsSuccessWithTheDiocese()
        {
            _repository.Diocese = new DioceseProfileResult { DioceseId = 1, Name = "Diocese of Springfield", ParishCount = 12 };

            var result = await Service().GetDioceseAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Diocese, result.ResultData);
        }

        [Fact]
        public async Task GetDioceseAsync_ParishGone_ReturnsNotFound()
        {
            var result = await Service().GetDioceseAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetDioceseAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetVicariateAsync_Found_ReturnsSuccessWithTheVicariate()
        {
            _repository.Vicariate = new VicariateProfileResult { VicariateId = 3, Name = "North" };

            var result = await Service().GetVicariateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Vicariate, result.ResultData);
        }

        [Fact]
        public async Task GetVicariateAsync_ParishWithoutAVicariate_ReturnsNotFoundWithNoVicariate()
        {
            var result = await Service().GetVicariateAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.NoVicariate, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetVicariateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetVicariateAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetVicariateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetVicariateAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
