namespace CatholicConnect.Diocese.Application.Tests.Services.MissionParish
{
    /// <summary>
    /// Tests for <see cref="MissionParishService"/>: every outcome of the mission parish screens with its status code and message.
    /// </summary>
    public class MissionParishServiceTests
    {
        private readonly FakeMissionParishRepository _repository = new();

        private MissionParishService Service(UserContextData? user = null)
        {
            return new MissionParishService(_repository, user ?? TestUsers.SignedIn(), NullLogger<MissionParishService>.Instance);
        }

        [Fact]
        public async Task GetMissionParishListAsync_SignedIn_ReturnsThePage()
        {
            var result = await Service().GetMissionParishListAsync(new MissionParishQueryDTO { MainParishId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<MissionParishBaseResult>>(result.ResultData);
        }

        [Fact]
        public async Task GetMissionParishListAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetMissionParishListAsync(new MissionParishQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetMissionParishListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMissionParishListAsync(new MissionParishQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetMissionParishByIdAsync_Found_ReturnsIt()
        {
            _repository.MissionParish = new MissionParishResult { Id = 7 };

            Assert.Same(_repository.MissionParish, (await Service().GetMissionParishByIdAsync(7)).ResultData);
        }

        [Fact]
        public async Task GetMissionParishByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetMissionParishByIdAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMissionParishOptionsAsync_SignedIn_ReturnsTheLists()
        {
            Assert.IsType<MissionParishOptionsResult>((await Service().GetMissionParishOptionsAsync()).ResultData);
        }

        [Fact]
        public async Task GetMissionParishOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMissionParishOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task AddMissionParishAsync_NewId_ReturnsCreated()
        {
            _repository.AddResult = 30;

            var result = await Service().AddMissionParishAsync(new MissionParishDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(30, result.ResultData);
        }

        [Theory]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.Conflict, DioceseMessages.ParishCodeExists)]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, DioceseMessages.ParishEmailExists)]
        [InlineData(ParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry)]
        [InlineData(ParishSaveStatus.InvalidParent, ErrorCodes.UnprocessableEntity, DioceseMessages.MainParishInvalid)]
        [InlineData(ParishSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired)]
        [InlineData(ParishSaveStatus.InvalidClergy, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddMissionParishAsync_RefusedByTheProcedure_MapsToStatusAndMessage(ParishSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddMissionParishAsync(new MissionParishDTO());

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task AddMissionParishAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AddMissionParishAsync(new MissionParishDTO())).StatusCode);
        }

        [Theory]
        [InlineData(ParishSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, DioceseMessages.ParishEmailExists)]
        [InlineData(ParishSaveStatus.InvalidParent, ErrorCodes.UnprocessableEntity, DioceseMessages.MainParishInvalid)]
        [InlineData(ParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry)]
        public async Task UpdateMissionParishAsync_ProcedureResult_MapsToStatusAndMessage(ParishSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { Id = 7 });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { Id = 7 })).StatusCode);
        }

        [Theory]
        [InlineData(ParishSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishSaveStatus.HasFamilies, ErrorCodes.Conflict, DioceseMessages.MissionParishHasFamilies)]
        [InlineData(ParishSaveStatus.HasInstitutions, ErrorCodes.Conflict, DioceseMessages.MissionParishHasInstitutions)]
        public async Task DeleteMissionParishAsync_ProcedureResult_MapsToStatusAndMessage(ParishSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().DeleteMissionParishAsync(7);

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMissionParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteMissionParishAsync(7)).StatusCode);
        }
    }
}
