namespace CatholicConnect.Parish.Application.Tests.Services.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionService"/>: every outcome of the list, the read, the options, the add, the update and the delete with its exact status
    /// code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class InstitutionServiceTests
    {
        private readonly FakeInstitutionRepository _repository = new();

        private InstitutionService Service(UserContextData? user = null)
        {
            return new InstitutionService(_repository, user ?? TestUsers.SignedIn(), NullLogger<InstitutionService>.Instance);
        }

        private static InstitutionSaveResult Outcome(InstitutionSaveStatus status)
        {
            return new InstitutionSaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetInstitutionListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<InstitutionListResult> { Items = [new InstitutionListResult { Id = 3 }], TotalCount = 1 };
            var query = new InstitutionQueryDTO();

            var result = await Service().GetInstitutionListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetInstitutionListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetInstitutionListAsync(new InstitutionQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetInstitutionListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInstitutionListAsync(new InstitutionQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetInstitutionListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetInstitutionListAsync(null!));
        }

        [Fact]
        public async Task GetInstitutionByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Institution = new InstitutionResult { Id = 4 };

            var result = await Service().GetInstitutionByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Institution, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetInstitutionByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetInstitutionByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetInstitutionByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetInstitutionByIdAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetInstitutionByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInstitutionByIdAsync(4);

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
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddInstitutionAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new InstitutionSaveResult { Result = 31 };
            var input = new InstitutionDTO { Code = "SCH-1" };

            var result = await Service().AddInstitutionAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(InstitutionSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.InstitutionCodeExists)]
        [InlineData(InstitutionSaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.InstitutionEmailExists)]
        [InlineData(InstitutionSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(InstitutionSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(InstitutionSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((InstitutionSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddInstitutionAsync_Refused_ReturnsTheMappedStatusAndMessage(InstitutionSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddInstitutionAsync(new InstitutionDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddInstitutionAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddInstitutionAsync(new InstitutionDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddInstitutionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddInstitutionAsync(new InstitutionDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddInstitutionAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddInstitutionAsync(null!));
        }

        [Fact]
        public async Task UpdateInstitutionAsync_Done_ReturnsUpdated()
        {
            var input = new InstitutionUpdateDTO { Id = 4 };

            var result = await Service().UpdateInstitutionAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(InstitutionSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(InstitutionSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.InstitutionCodeExists)]
        [InlineData(InstitutionSaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.InstitutionEmailExists)]
        [InlineData(InstitutionSaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        public async Task UpdateInstitutionAsync_Refused_ReturnsTheMappedStatusAndMessage(InstitutionSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateInstitutionAsync(new InstitutionUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateInstitutionAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateInstitutionAsync(new InstitutionUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateInstitutionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateInstitutionAsync(new InstitutionUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateInstitutionAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateInstitutionAsync(null!));
        }

        [Fact]
        public async Task DeleteInstitutionAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteInstitutionAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteInstitutionAsync_Missing_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(InstitutionSaveStatus.NotFound);

            var result = await Service().DeleteInstitutionAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteInstitutionAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteInstitutionAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteInstitutionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteInstitutionAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_Done_ReturnsTheFallback()
        {
            var (code, message) = InstitutionService.MapRefusal(InstitutionSaveStatus.Done, ErrorMessages.SaveFailed);

            Assert.Equal(ErrorCodes.InternalServerError, code);
            Assert.Equal(ErrorMessages.SaveFailed, message);
        }
    }
}
