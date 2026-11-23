namespace CatholicConnect.Diocese.Application.Tests.Services.Diocese
{
    /// <summary>
    /// Tests for <see cref="DioceseService"/>: every outcome of the diocese details screen with its status code and message.
    /// </summary>
    public class DioceseServiceTests
    {
        private readonly FakeDioceseRepository _repository = new();
        private readonly FakeLegacySyncQueueService _sync = new();

        private DioceseService Service(UserContextData? user = null)
        {
            return new DioceseService(_repository, user ?? TestUsers.SignedIn(), _sync, NullLogger<DioceseService>.Instance);
        }

        [Fact]
        public async Task GetDioceseAsync_Found_ReturnsTheDiocese()
        {
            _repository.Diocese = new DioceseResult { Id = 1, Name = "Diocese" };

            var result = await Service().GetDioceseAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Diocese, result.ResultData);
        }

        [Fact]
        public async Task GetDioceseAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetDioceseAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDioceseAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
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
        public async Task GetDioceseOptionsAsync_SignedIn_ReturnsTheLists()
        {
            var result = await Service().GetDioceseOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<DioceseOptionsResult>(result.ResultData);
        }

        [Fact]
        public async Task GetDioceseOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDioceseOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetDioceseOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDioceseOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(DioceseUpdateStatus.Updated, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DioceseUpdateStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DioceseUpdateStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.DioceseNameExists)]
        [InlineData(DioceseUpdateStatus.InvalidPerson, ErrorCodes.UnprocessableEntity, DioceseMessages.DiocesePersonInvalid)]
        [InlineData(DioceseUpdateStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry)]
        public async Task UpdateDioceseAsync_ProcedureResult_MapsToStatusAndMessage(DioceseUpdateStatus status, int expectedCode, string expectedMessage)
        {
            _repository.UpdateStatus = status;

            var result = await Service().UpdateDioceseAsync(new DioceseDTO());

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public void DioceseNameExists_IsATitleCaseSentence()
        {
            Assert.Equal("A Diocese With This Name Already Exists.", DioceseMessages.DioceseNameExists);
        }

        [Fact]
        public async Task UpdateDioceseAsync_NameExists_ReturnsConflictWithTheCatalogMessageAndNoData()
        {
            _repository.UpdateStatus = DioceseUpdateStatus.NameExists;

            var result = await Service().UpdateDioceseAsync(new DioceseDTO { Name = "Taken" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.DioceseNameExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateDioceseAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateDioceseAsync(new DioceseDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task UpdateDioceseAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateDioceseAsync(new DioceseDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task UpdateDioceseAsync_Updated_UpdatesTheLegacyDioceseOfTheSignedInDiocese()
        {
            _repository.UpdateStatus = DioceseUpdateStatus.Updated;

            var result = await Service().UpdateDioceseAsync(new DioceseDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("EnqueueAsync:Diocese:1", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task UpdateDioceseAsync_LegacyUpdateFails_KeepsTheSuccessAnswer()
        {
            _repository.UpdateStatus = DioceseUpdateStatus.Updated;
            _sync.Result = false;

            var result = await Service().UpdateDioceseAsync(new DioceseDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(DioceseUpdateStatus.NotFound)]
        [InlineData(DioceseUpdateStatus.NameExists)]
        public async Task UpdateDioceseAsync_NotUpdated_DoesNotCallTheLegacySync(DioceseUpdateStatus status)
        {
            _repository.UpdateStatus = status;

            _ = await Service().UpdateDioceseAsync(new DioceseDTO());

            Assert.Empty(_sync.Calls);
        }
    }
}
