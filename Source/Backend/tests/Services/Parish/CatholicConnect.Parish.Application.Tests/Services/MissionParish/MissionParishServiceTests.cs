namespace CatholicConnect.Parish.Application.Tests.Services.MissionParish
{
    /// <summary>
    /// Tests for <see cref="MissionParishService"/>: every outcome of the list, read, options, add, update and delete operations with its exact status code
    /// and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class MissionParishServiceTests
    {
        private readonly FakeMissionParishRepository _repository = new();

        private MissionParishService Service(UserContextData? user = null)
        {
            return new MissionParishService(_repository, user ?? TestUsers.SignedIn(), NullLogger<MissionParishService>.Instance);
        }

        private static MissionParishSaveResult Outcome(MissionParishSaveStatus status)
        {
            return new MissionParishSaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetMissionParishListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<MissionParishBaseResult> { Items = [new MissionParishBaseResult { Id = 3, Name = "St. Joseph Mission" }], TotalCount = 1 };
            var query = new MissionParishQueryDTO();

            var result = await Service().GetMissionParishListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMissionParishListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMissionParishListAsync(new MissionParishQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMissionParishListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMissionParishListAsync(new MissionParishQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetMissionParishByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Mission = new MissionParishResult { Id = 3, Name = "St. Joseph Mission" };

            var result = await Service().GetMissionParishByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Mission, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMissionParishByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetMissionParishByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMissionParishByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMissionParishByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetMissionParishByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMissionParishByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddMissionParishAsync_NewRow_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new MissionParishSaveResult { Result = 41 };
            var input = new MissionParishDTO { Name = "St. Joseph Mission" };

            var result = await Service().AddMissionParishAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(MissionParishSaveStatus.CodeExists, ErrorCodes.Conflict, "A Parish Or Mission Parish With This Id Already Exists.")]
        [InlineData(MissionParishSaveStatus.EmailExists, ErrorCodes.Conflict, "A Parish Or Mission Parish With This Email Already Exists.")]
        [InlineData(MissionParishSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, "Id Is Required.")]
        [InlineData(MissionParishSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, "Mission Parishes Can Only Be Added To A Parish.")]
        [InlineData(MissionParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, "The Selected State Does Not Belong To The Country.")]
        [InlineData(MissionParishSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, "State Is Required For The Selected Country.")]
        public async Task AddMissionParishAsync_Refused_ReturnsTheStatusAndMessage(MissionParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddMissionParishAsync(new MissionParishDTO { Name = "x" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddMissionParishAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome(MissionParishSaveStatus.InUse);

            var result = await Service().AddMissionParishAsync(new MissionParishDTO { Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddMissionParishAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddMissionParishAsync(new MissionParishDTO { Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddMissionParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddMissionParishAsync(new MissionParishDTO { Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_Updated_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new MissionParishUpdateDTO { Id = 3, Name = "St. Joseph Mission" };

            var result = await Service().UpdateMissionParishAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(MissionParishSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(MissionParishSaveStatus.EmailExists, ErrorCodes.Conflict, "A Parish Or Mission Parish With This Email Already Exists.")]
        [InlineData(MissionParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, "The Selected State Does Not Belong To The Country.")]
        [InlineData(MissionParishSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, "State Is Required For The Selected Country.")]
        public async Task UpdateMissionParishAsync_Refused_ReturnsTheStatusAndMessage(MissionParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { Id = 3, Name = "x" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome(MissionParishSaveStatus.CodeExists);

            var result = await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { Id = 3, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateMissionParishAsync(new MissionParishUpdateDTO { Id = 3, Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateMissionParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateMissionParishAsync(new MissionParishUpdateDTO { Id = 3, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteMissionParishAsync_Deleted_ReturnsSuccessWithDeletedSuccessfully()
        {
            var result = await Service().DeleteMissionParishAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(MissionParishSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(MissionParishSaveStatus.InUse, ErrorCodes.Conflict, "This Mission Parish Has Users And Cannot Be Deleted.")]
        [InlineData(MissionParishSaveStatus.HasFamilies, ErrorCodes.Conflict, "This Mission Parish Has Families And Cannot Be Deleted.")]
        [InlineData(MissionParishSaveStatus.HasInstitutions, ErrorCodes.Conflict, "This Mission Parish Has Institutions And Cannot Be Deleted.")]
        public async Task DeleteMissionParishAsync_Refused_ReturnsTheStatusAndMessage(MissionParishSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteMissionParishAsync(9);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMissionParishAsync_UnexpectedStatus_ReturnsDeleteFailed()
        {
            _repository.Outcome = Outcome(MissionParishSaveStatus.EmailExists);

            var result = await Service().DeleteMissionParishAsync(9);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task GetAndDeleteMissionParish_IdentifierBelowOne_ReturnBadRequestWithoutReadingData(int id)
        {
            var read = await Service().GetMissionParishByIdAsync(id);
            var deleted = await Service().DeleteMissionParishAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, read.StatusCode);
            Assert.Equal(ErrorCodes.BadRequest, deleted.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, deleted.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteMissionParishAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteMissionParishAsync(9);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteMissionParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteMissionParishAsync(9);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
