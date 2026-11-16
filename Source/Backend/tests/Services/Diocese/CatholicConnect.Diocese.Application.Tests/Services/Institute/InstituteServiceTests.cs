namespace CatholicConnect.Diocese.Application.Tests.Services.Institute
{
    /// <summary>
    /// Tests for <see cref="InstituteService"/>: every outcome of the institute screens with its status code and message.
    /// </summary>
    public class InstituteServiceTests
    {
        private readonly FakeInstituteRepository _repository = new();

        private InstituteService Service(UserContextData? user = null)
        {
            return new InstituteService(_repository, user ?? TestUsers.SignedIn(), NullLogger<InstituteService>.Instance);
        }

        [Fact]
        public async Task GetInstituteListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetInstituteListAsync(new InstituteQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<InstituteSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
        }

        [Fact]
        public async Task GetInstituteListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetInstituteListAsync(new InstituteQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetInstituteListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInstituteListAsync(new InstituteQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetInstituteByIdAsync_Found_ReturnsTheInstitute()
        {
            _repository.Institute = new InstituteResult { Id = 5 };

            var result = await Service().GetInstituteByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Institute, result.ResultData);
        }

        [Fact]
        public async Task GetInstituteByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetInstituteByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetInstituteByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetInstituteByIdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetInstituteByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInstituteByIdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddInstituteAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.AddResult = 42;

            var result = await Service().AddInstituteAsync(new InstituteDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Theory]
        [InlineData(InstituteSaveStatus.CodeExists, ErrorCodes.Conflict, DioceseMessages.InstituteCodeExists)]
        [InlineData(InstituteSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.InstituteNameExists)]
        [InlineData(InstituteSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddInstituteAsync_RefusedByTheProcedure_MapsToStatusAndMessage(InstituteSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddInstituteAsync(new InstituteDTO());

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddInstituteAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddInstituteAsync(new InstituteDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddInstituteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddInstituteAsync(new InstituteDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstituteSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(InstituteSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(InstituteSaveStatus.CodeExists, ErrorCodes.Conflict, DioceseMessages.InstituteCodeExists)]
        [InlineData(InstituteSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.InstituteNameExists)]
        public async Task UpdateInstituteAsync_ProcedureResult_MapsToStatusAndMessage(InstituteSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().UpdateInstituteAsync(new InstituteUpdateDTO { Id = 5 });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateInstituteAsync_UnknownStatus_ReturnsSaveFailed()
        {
            _repository.Status = (InstituteSaveStatus)(-77);

            var result = await Service().UpdateInstituteAsync(new InstituteUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateInstituteAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateInstituteAsync(new InstituteUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateInstituteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateInstituteAsync(new InstituteUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(InstituteSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(InstituteSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(InstituteSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(InstituteSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteInstituteAsync_ProcedureResult_MapsToStatusAndMessage(InstituteSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().DeleteInstituteAsync(5);

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteInstituteAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteInstituteAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteInstituteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteInstituteAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
