namespace CatholicConnect.Event.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for <see cref="SupportDataService"/>: every outcome of the list, read, country, state, add, update and delete operations with its exact
    /// status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class SupportDataServiceTests
    {
        private readonly FakeSupportDataRepository _repository = new();

        private SupportDataService Service(UserContextData? user = null)
        {
            return new SupportDataService(_repository, user ?? TestUsers.SignedIn(), NullLogger<SupportDataService>.Instance);
        }

        private static SupportDataSaveResult Outcome(SupportDataSaveStatus status)
        {
            return new SupportDataSaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetSupportDataListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<SupportDataResult> { Items = [new SupportDataResult { Id = 3, Name = "Church" }], TotalCount = 1 };
            var query = new SupportDataQueryDTO { NodeId = 1 };

            var result = await Service().GetSupportDataListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSupportDataListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetSupportDataListAsync(new SupportDataQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSupportDataListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSupportDataListAsync(new SupportDataQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Row = new SupportDataEditResult { Id = 3, Name = "Church", NodeId = 1 };
            var key = new SupportDataKeyDTO { NodeId = 1, Id = 3 };

            var result = await Service().GetSupportDataByIdAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_NotFound_ReturnsNotFoundWithNoRecordFound()
        {
            var result = await Service().GetSupportDataByIdAsync(new SupportDataKeyDTO { NodeId = 1, Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSupportDataByIdAsync(new SupportDataKeyDTO { NodeId = 1, Id = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSupportDataByIdAsync(new SupportDataKeyDTO { NodeId = 1, Id = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCountryListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CountryQueryDTO { Search = "b" };

            var result = await Service().GetCountryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Countries, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCountryListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCountryListAsync(new CountryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCountryListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCountryListAsync(new CountryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetStateListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new StateQueryDTO { CountryId = 1 };

            var result = await Service().GetStateListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.States, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetStateListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetStateListAsync(new StateQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetStateListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetStateListAsync(new StateQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_NewRow_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 41 };
            var input = new SupportDataDTO { NodeId = 1, Name = "Chapel" };

            var result = await Service().AddSupportDataAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.SupportDataNameExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.InUse)]
        [InlineData(SupportDataSaveStatus.NotFound)]
        public async Task AddSupportDataAsync_UnexpectedStatus_ReturnsSaveFailed(SupportDataSaveStatus status)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddSupportDataAsync(new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_Renamed_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new SupportDataDTO { NodeId = 3, Name = "Mass" };

            var result = await Service().UpdateSupportDataAsync(5, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NotFound);

            var result = await Service().UpdateSupportDataAsync(99, new SupportDataDTO { NodeId = 3, Name = "x" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().UpdateSupportDataAsync(5, new SupportDataDTO { NodeId = 5, Name = "x" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.SupportDataNameExists, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

            var result = await Service().UpdateSupportDataAsync(3, new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateSupportDataAsync(3, new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateSupportDataAsync(3, new SupportDataDTO { NodeId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_Deleted_ReturnsSuccessWithDeletedSuccessfully()
        {
            var key = new SupportDataKeyDTO { NodeId = 3, Id = 9 };

            var result = await Service().DeleteSupportDataAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NotFound);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { NodeId = 3, Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_InUse_ReturnsConflictWithTheInUseMessage()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { NodeId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("This record is in use and cannot be deleted.", result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_SystemRow_ReturnsConflictWithTheSystemRowMessage()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.SystemRow);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { NodeId = 4, Id = 9 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.SupportDataSystemRow, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_UnexpectedStatus_ReturnsDeleteFailed()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { NodeId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSupportDataAsync(new SupportDataKeyDTO { NodeId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { NodeId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
