namespace CatholicConnect.Diocese.Application.Tests.Services.Vicariate
{
    /// <summary>
    /// Tests for <see cref="VicariateService"/>: every outcome of the vicariate screens with its status code and message.
    /// </summary>
    public class VicariateServiceTests
    {
        private readonly FakeVicariateRepository _repository = new();

        private VicariateService Service(UserContextData? user = null)
        {
            return new VicariateService(_repository, user ?? TestUsers.SignedIn(), NullLogger<VicariateService>.Instance);
        }

        [Fact]
        public async Task GetVicariateListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetVicariateListAsync(new VicariateQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<VicariateBaseResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
        }

        [Fact]
        public async Task GetVicariateListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetVicariateListAsync(new VicariateQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetVicariateListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetVicariateListAsync(new VicariateQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetVicariateByIdAsync_Found_ReturnsTheVicariate()
        {
            _repository.Vicariate = new VicariateResult { Id = 5 };

            var result = await Service().GetVicariateByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Vicariate, result.ResultData);
        }

        [Fact]
        public async Task GetVicariateByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetVicariateByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetVicariateByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetVicariateByIdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetVicariateByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetVicariateByIdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetVicariateOptionsAsync_SignedIn_ReturnsTheLists()
        {
            var result = await Service().GetVicariateOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<VicariateOptionsResult>(result.ResultData);
        }

        [Fact]
        public async Task GetVicariateOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetVicariateOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetVicariateOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetVicariateOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddVicariateAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.AddResult = 42;

            var result = await Service().AddVicariateAsync(new VicariateDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Theory]
        [InlineData(VicariateSaveStatus.CodeExists, ErrorCodes.Conflict, DioceseMessages.VicariateCodeExists)]
        [InlineData(VicariateSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.VicariateNameExists)]
        [InlineData(VicariateSaveStatus.EmailExists, ErrorCodes.Conflict, DioceseMessages.VicariateEmailExists)]
        [InlineData(VicariateSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, DioceseMessages.VicariateCodeRequired)]
        [InlineData(VicariateSaveStatus.InvalidVicar, ErrorCodes.UnprocessableEntity, DioceseMessages.VicarInvalid)]
        [InlineData(VicariateSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddVicariateAsync_RefusedByTheProcedure_MapsToStatusAndMessage(VicariateSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddVicariateAsync(new VicariateDTO());

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddVicariateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddVicariateAsync(new VicariateDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task AddVicariateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddVicariateAsync(new VicariateDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(VicariateSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(VicariateSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(VicariateSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.VicariateNameExists)]
        [InlineData(VicariateSaveStatus.EmailExists, ErrorCodes.Conflict, DioceseMessages.VicariateEmailExists)]
        [InlineData(VicariateSaveStatus.InvalidVicar, ErrorCodes.UnprocessableEntity, DioceseMessages.VicarInvalid)]
        [InlineData(VicariateSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateVicariateAsync_ProcedureResult_MapsToStatusAndMessage(VicariateSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().UpdateVicariateAsync(new VicariateUpdateDTO { Id = 5 });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateVicariateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateVicariateAsync(new VicariateUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task UpdateVicariateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateVicariateAsync(new VicariateUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(VicariateSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(VicariateSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(VicariateSaveStatus.InUse, ErrorCodes.Conflict, DioceseMessages.VicariateInUse)]
        [InlineData(VicariateSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteVicariateAsync_ProcedureResult_MapsToStatusAndMessage(VicariateSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().DeleteVicariateAsync(5);

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteVicariateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteVicariateAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task DeleteVicariateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteVicariateAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetVicariateParishOptionsAsync_SignedIn_ReturnsTheParishes()
        {
            _repository.ParishOptions = [new VicariateParishOptionResult { Id = 11, Name = "St. Mary", Code = "P11", PastorName = "John Doe", City = "Austin" }];

            var result = await Service().GetVicariateParishOptionsAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.ParishOptions, result.ResultData);
        }

        [Fact]
        public async Task GetVicariateParishOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetVicariateParishOptionsAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetVicariateParishOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetVicariateParishOptionsAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(VicariateSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(VicariateSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(VicariateSaveStatus.InvalidParish, ErrorCodes.UnprocessableEntity, DioceseMessages.VicariateParishInvalid)]
        [InlineData(VicariateSaveStatus.ParishInOtherVicariate, ErrorCodes.UnprocessableEntity, DioceseMessages.VicariateParishInOtherVicariate)]
        [InlineData(VicariateSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddParishesToVicariateAsync_ProcedureResult_MapsToStatusAndMessage(VicariateSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().AddParishesToVicariateAsync(new VicariateParishDTO { VicariateId = 5, ParishIds = [11] });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task AddParishesToVicariateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddParishesToVicariateAsync(new VicariateParishDTO { VicariateId = 5, ParishIds = [11] });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task AddParishesToVicariateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddParishesToVicariateAsync(new VicariateParishDTO { VicariateId = 5, ParishIds = [11] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
