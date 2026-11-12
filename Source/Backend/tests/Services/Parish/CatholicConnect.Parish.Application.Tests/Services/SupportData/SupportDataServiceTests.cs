namespace CatholicConnect.Parish.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for <see cref="SupportDataService"/>: every outcome of the list, read, study level options, add, update and delete operations with its exact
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
            _repository.Page = new PagedResult<SupportDataResult> { Items = [new SupportDataResult { Id = 3, Name = "Admin", IsSystem = true }], TotalCount = 1 };
            var query = new SupportDataQueryDTO { SupportDataId = 2 };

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
            _repository.Row = new SupportDataEditResult { Id = 3, Name = "Primary" };
            var key = new SupportDataKeyDTO { SupportDataId = 3, Id = 3 };

            var result = await Service().GetSupportDataByIdAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_NotFound_ReturnsNotFoundWithNoRecordFound()
        {
            var result = await Service().GetSupportDataByIdAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSupportDataByIdAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSupportDataByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSupportDataByIdAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetStudyLevelOptionListAsync_StudyLevels_ReturnsSuccessWithTheList()
        {
            _repository.StudyLevels = [new SupportDataBaseResult { Id = 1, Name = "Primary" }];

            var result = await Service().GetStudyLevelOptionListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.StudyLevels, result.ResultData);
        }

        [Fact]
        public async Task GetStudyLevelOptionListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetStudyLevelOptionListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetStudyLevelOptionListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetStudyLevelOptionListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_NewRow_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 41 };
            var input = new SupportDataDTO { SupportDataId = 1, Name = "Hymn" };

            var result = await Service().AddSupportDataAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        [InlineData(7)]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflict(int node)
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = node, Name = "x", StudyLevelId = 1 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.SupportDataNameExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddSupportDataAsync_InvalidStudyLevel_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InvalidStudyLevel);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 4, Name = "x", StudyLevelId = 999 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.StudyLevelInvalid, result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.InUse)]
        [InlineData(SupportDataSaveStatus.SystemRole)]
        [InlineData(SupportDataSaveStatus.NotFound)]
        public async Task AddSupportDataAsync_UnexpectedStatus_ReturnsSaveFailed(SupportDataSaveStatus status)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_Renamed_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new SupportDataUpdateDTO { SupportDataId = 3, Id = 5, Name = "Primary" };

            var result = await Service().UpdateSupportDataAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NotFound);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 3, Id = 99, Name = "x" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 5, Id = 5, Name = "x" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.SupportDataNameExists, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_SystemRole_ReturnsForbiddenWithTheReadOnlyMessage()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.SystemRole);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 2, Id = 1, Name = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.SystemRoleReadOnly, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_InvalidStudyLevel_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InvalidStudyLevel);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 4, Id = 3, Name = "x", StudyLevelId = 999 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.StudyLevelInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 3, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 3, Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 3, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_Deleted_ReturnsSuccessWithDeletedSuccessfully()
        {
            var key = new SupportDataKeyDTO { SupportDataId = 3, Id = 9 };

            var result = await Service().DeleteSupportDataAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NotFound);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 3, Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_SystemRole_ReturnsForbiddenWithTheReadOnlyMessage()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.SystemRole);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 2, Id = 1 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.SystemRoleReadOnly, result.StatusMessage);
        }

        [Theory]
        [InlineData(2, "This Role Is In Use And Cannot Be Deleted.")]
        [InlineData(3, "This Record Is In Use And Cannot Be Deleted.")]
        [InlineData(6, "This Record Is In Use And Cannot Be Deleted.")]
        public async Task DeleteSupportDataAsync_InUse_ReturnsConflictWithTheNodeMessage(int node, string message)
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = node, Id = 9 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.NameExists)]
        [InlineData(SupportDataSaveStatus.InvalidStudyLevel)]
        public async Task DeleteSupportDataAsync_UnexpectedStatus_ReturnsDeleteFailed(SupportDataSaveStatus status)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 3, Id = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
