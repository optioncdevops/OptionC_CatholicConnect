namespace CatholicConnect.Diocese.Application.Tests.Services.Cluster
{
    /// <summary>
    /// Tests for <see cref="ClusterService"/>: every outcome of the cluster screens with its status code and message, and the Notes sanitised before saving.
    /// </summary>
    public class ClusterServiceTests
    {
        private readonly FakeClusterRepository _repository = new();

        private ClusterService Service(UserContextData? user = null)
        {
            return new ClusterService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ClusterService>.Instance);
        }

        [Fact]
        public async Task GetClusterListAsync_SignedIn_ReturnsThePage()
        {
            var result = await Service().GetClusterListAsync(new ClusterQueryDTO { ParishId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<ClusterSummaryResult>>(result.ResultData);
        }

        [Fact]
        public async Task EveryAction_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var service = Service(TestUsers.Anonymous());

            var results = new[]
            {
                await service.GetClusterListAsync(new ClusterQueryDTO()),
                await service.GetClusterByIdAsync(1),
                await service.GetClusterOptionsAsync(),
                await service.AddClusterAsync(new ClusterDTO()),
                await service.UpdateClusterAsync(new ClusterUpdateDTO()),
                await service.DeleteClusterAsync(1)
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var results = new[]
            {
                await service.GetClusterListAsync(new ClusterQueryDTO()),
                await service.GetClusterByIdAsync(1),
                await service.GetClusterOptionsAsync(),
                await service.AddClusterAsync(new ClusterDTO()),
                await service.UpdateClusterAsync(new ClusterUpdateDTO()),
                await service.DeleteClusterAsync(1)
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
        }

        [Fact]
        public async Task GetClusterByIdAsync_Found_ReturnsIt()
        {
            _repository.Cluster = new ClusterResult { Id = 7 };

            Assert.Same(_repository.Cluster, (await Service().GetClusterByIdAsync(7)).ResultData);
        }

        [Fact]
        public async Task GetClusterByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetClusterByIdAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetClusterOptionsAsync_SignedIn_ReturnsTheLists()
        {
            Assert.IsType<ClusterOptionsResult>((await Service().GetClusterOptionsAsync()).ResultData);
        }

        [Fact]
        public async Task AddClusterAsync_NewId_ReturnsCreated()
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = 30 };

            var result = await Service().AddClusterAsync(new ClusterDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(30, result.ResultData);
        }

        [Theory]
        [InlineData(ClusterSaveStatus.CodeExists, ErrorCodes.Conflict, DioceseMessages.ClusterCodeExists)]
        [InlineData(ClusterSaveStatus.TooFewParishes, ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterTooFewParishes)]
        [InlineData(ClusterSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterParishInvalid)]
        [InlineData(ClusterSaveStatus.MainParishNotInCluster, ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterMainParishNotInCluster)]
        [InlineData(ClusterSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired)]
        [InlineData(ClusterSaveStatus.PastorNotAvailable, ErrorCodes.Conflict, DioceseMessages.ClusterPastorNotAvailable)]
        [InlineData(ClusterSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddClusterAsync_RefusedByTheProcedure_MapsToStatusAndMessage(ClusterSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = (int)status };

            var result = await Service().AddClusterAsync(new ClusterDTO());

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddClusterAsync_ParishInOtherCluster_NamesTheParish()
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = (int)ClusterSaveStatus.ParishInOtherCluster, ParishName = "St. Mary" };

            var result = await Service().AddClusterAsync(new ClusterDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("St. Mary Is Already In Another Cluster.", result.StatusMessage);
        }

        [Fact]
        public async Task AddClusterAsync_ParishHasPriest_NamesTheParish()
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = (int)ClusterSaveStatus.ParishHasPriest, ParishName = "St. Mary" };

            var result = await Service().AddClusterAsync(new ClusterDTO { PastorId = 8 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("St. Mary Already Has A Parish Priest.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateClusterAsync_ParishHasPriestWithoutName_UsesTheGeneralName()
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = (int)ClusterSaveStatus.ParishHasPriest };

            var result = await Service().UpdateClusterAsync(new ClusterUpdateDTO { Id = 3, PastorId = 8 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("A Selected Parish Already Has A Parish Priest.", result.StatusMessage);
        }

        [Fact]
        public async Task UpdateClusterAsync_ParishInOtherClusterWithoutName_UsesTheGeneralName()
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = (int)ClusterSaveStatus.ParishInOtherCluster };

            var result = await Service().UpdateClusterAsync(new ClusterUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("A Selected Parish Is Already In Another Cluster.", result.StatusMessage);
        }

        [Theory]
        [InlineData(ClusterSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(ClusterSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ClusterSaveStatus.MainParishLocked, ErrorCodes.Conflict, DioceseMessages.ClusterMainParishLocked)]
        [InlineData(ClusterSaveStatus.PastorNotAvailable, ErrorCodes.Conflict, DioceseMessages.ClusterPastorNotAvailable)]
        [InlineData(ClusterSaveStatus.TooFewParishes, ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterTooFewParishes)]
        [InlineData(ClusterSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterParishInvalid)]
        [InlineData(ClusterSaveStatus.MainParishNotInCluster, ErrorCodes.UnprocessableEntity, DioceseMessages.ClusterMainParishNotInCluster)]
        [InlineData(ClusterSaveStatus.HasClergy, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateClusterAsync_Outcome_MapsToStatusAndMessage(ClusterSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Outcome = new ClusterSaveOutcomeResult { Result = (int)status };

            var result = await Service().UpdateClusterAsync(new ClusterUpdateDTO { Id = 3 });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Theory]
        [InlineData(ClusterSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(ClusterSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ClusterSaveStatus.HasClergy, ErrorCodes.Conflict, DioceseMessages.ClusterHasClergy)]
        [InlineData(ClusterSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(ClusterSaveStatus.ParishHasPriest, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteClusterAsync_Outcome_MapsToStatusAndMessage(ClusterSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().DeleteClusterAsync(5);

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task AddClusterAsync_UnsafeNotes_AreSanitisedBeforeTheRepositoryIsCalled()
        {
            await Service().AddClusterAsync(new ClusterDTO { Notes = "<p>Shared <b onclick=\"steal()\">care</b></p><script>alert(1)</script>" });

            string saved = Assert.IsType<string>(_repository.ReceivedNotes);
            Assert.DoesNotContain("<script", saved, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onclick", saved, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<b>care</b>", saved, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UpdateClusterAsync_EmptyEditor_IsSavedAsNull()
        {
            await Service().UpdateClusterAsync(new ClusterUpdateDTO { Id = 3, Notes = "<p><br></p>" });

            Assert.Null(_repository.ReceivedNotes);
        }
    }
}
