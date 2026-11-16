namespace CatholicConnect.Diocese.Application.Tests.Services.Program
{
    /// <summary>
    /// Tests for <see cref="ProgramService"/>: every outcome of the program screens with its status code and message.
    /// </summary>
    public class ProgramServiceTests
    {
        private readonly FakeProgramRepository _repository = new();

        private ProgramService Service(UserContextData? user = null)
        {
            return new ProgramService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ProgramService>.Instance);
        }

        [Fact]
        public async Task GetProgramListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetProgramListAsync(new ProgramQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<ProgramSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
        }

        [Fact]
        public async Task GetProgramListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetProgramListAsync(new ProgramQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetProgramListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetProgramListAsync(new ProgramQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetProgramByIdAsync_Found_ReturnsTheProgram()
        {
            _repository.Program = new ProgramResult { Id = 5 };

            var result = await Service().GetProgramByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Program, result.ResultData);
        }

        [Fact]
        public async Task GetProgramByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetProgramByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetProgramByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetProgramByIdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetProgramByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetProgramByIdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddProgramAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.AddResult = 12;

            var result = await Service().AddProgramAsync(new ProgramDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        [Fact]
        public async Task AddProgramAsync_NameExists_ReturnsConflictWithItsMessage()
        {
            _repository.AddResult = (int)ProgramSaveStatus.NameExists;

            var result = await Service().AddProgramAsync(new ProgramDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.ProgramNameExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(ProgramSaveStatus.NotFound)]
        [InlineData(ProgramSaveStatus.Done)]
        [InlineData(ProgramSaveStatus.HasActivities)]
        public async Task AddProgramAsync_AnyOtherNonPositiveResult_ReturnsSaveFailed(ProgramSaveStatus status)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddProgramAsync(new ProgramDTO());

            Assert.Equal(status == ProgramSaveStatus.Done ? ErrorCodes.Created : ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddProgramAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddProgramAsync(new ProgramDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddProgramAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddProgramAsync(new ProgramDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateProgramAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().UpdateProgramAsync(new ProgramUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Theory]
        [InlineData(ProgramSaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(ProgramSaveStatus.NameExists, ErrorCodes.Conflict)]
        [InlineData(ProgramSaveStatus.HasActivities, ErrorCodes.InternalServerError)]
        public async Task UpdateProgramAsync_Refused_MapsTheStatus(ProgramSaveStatus status, int expected)
        {
            _repository.Status = status;

            var result = await Service().UpdateProgramAsync(new ProgramUpdateDTO { Id = 5 });

            Assert.Equal(expected, result.StatusCode);
        }

        [Fact]
        public async Task UpdateProgramAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateProgramAsync(new ProgramUpdateDTO())).StatusCode);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateProgramAsync(new ProgramUpdateDTO { Id = 5 })).StatusCode);
        }

        [Fact]
        public async Task DeleteProgramAsync_Done_ReturnsDeletedSuccessfully()
        {
            var result = await Service().DeleteProgramAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProgramAsync_NotFound_ReturnsNotFound()
        {
            _repository.Status = ProgramSaveStatus.NotFound;

            var result = await Service().DeleteProgramAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProgramAsync_HasActivities_ReturnsConflictWithItsMessage()
        {
            _repository.Status = ProgramSaveStatus.HasActivities;

            var result = await Service().DeleteProgramAsync(5);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.ProgramHasActivities, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProgramAsync_AnythingElse_ReturnsDeleteFailed()
        {
            _repository.Status = ProgramSaveStatus.NameExists;

            var result = await Service().DeleteProgramAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteProgramAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteProgramAsync(5)).StatusCode);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteProgramAsync(5)).StatusCode);
        }
    }
}
