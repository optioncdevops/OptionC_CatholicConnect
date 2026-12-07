namespace CatholicConnect.Diocese.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for <see cref="SupportDataService"/>: every outcome of the list, read, add, update and delete operations with its exact status code and message, the refusal of a write
    /// on a global lookup list before any data is touched, the unauthenticated refusal and the exception path.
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
            _repository.Page = new PagedResult<SupportDataResult> { Items = [new SupportDataResult { Id = 1, Name = "Admin", IsSystem = true }], TotalCount = 1 };
            var query = new SupportDataQueryDTO { SupportDataId = 1 };

            var result = await Service().GetSupportDataListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData((int)SupportDataNode.Designation)]
        [InlineData((int)SupportDataNode.EducationLevel)]
        [InlineData((int)SupportDataNode.Program)]
        [InlineData((int)SupportDataNode.MinistriesRole)]
        public async Task GetSupportDataListAsync_GlobalLookupList_IsReadable(int node)
        {
            var result = await Service().GetSupportDataListAsync(new SupportDataQueryDTO { SupportDataId = node });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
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
            _repository.Row = new SupportDataEditResult { Id = 12, Name = "Chancellor" };
            var key = new SupportDataKeyDTO { SupportDataId = 1, Id = 12 };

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
        public async Task AddSupportDataAsync_NewRole_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 41 };
            var input = new SupportDataDTO { SupportDataId = 1, Name = "Chancellor" };

            var result = await Service().AddSupportDataAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "Admin" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.SupportDataNameExists, result.StatusMessage);
            Assert.Equal("A Role With This Name Already Exists.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData((int)SupportDataNode.Designation)]
        [InlineData((int)SupportDataNode.EducationLevel)]
        [InlineData((int)SupportDataNode.Program)]
        [InlineData((int)SupportDataNode.MinistriesRole)]
        public async Task AddSupportDataAsync_GlobalLookupList_ReturnsForbiddenWithoutTouchingData(int node)
        {
            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = node, Name = "New" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.SupportDataReadOnly, result.StatusMessage);
            Assert.Equal("This List Is Shared By Every Diocese And Is Read Only.", result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddSupportDataAsync_ProcedureSaysReadOnlyList_ReturnsForbidden()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.ReadOnlyList);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "New" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.SupportDataReadOnly, result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.InUse)]
        [InlineData(SupportDataSaveStatus.SystemRole)]
        [InlineData(SupportDataSaveStatus.NotFound)]
        public async Task AddSupportDataAsync_OutcomeAnInsertNeverGives_ReturnsInternalServerErrorWithSaveFailed(SupportDataSaveStatus status)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "New" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "New" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 1, Name = "New" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_Done_ReturnsSuccess()
        {
            var input = new SupportDataUpdateDTO { SupportDataId = 1, Id = 12, Name = "Chancellor General" };

            var result = await Service().UpdateSupportDataAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NotFound);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 99, Name = "X" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 12, Name = "Admin" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.SupportDataNameExists, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_GlobalRole_ReturnsForbidden()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.SystemRole);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 1, Name = "Admin 2" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.SystemRoleReadOnly, result.StatusMessage);
            Assert.Equal("A System Role Is Read Only And Cannot Be Renamed Or Deleted.", result.StatusMessage);
        }

        [Theory]
        [InlineData((int)SupportDataNode.Designation)]
        [InlineData((int)SupportDataNode.EducationLevel)]
        [InlineData((int)SupportDataNode.Program)]
        [InlineData((int)SupportDataNode.MinistriesRole)]
        public async Task UpdateSupportDataAsync_GlobalLookupList_ReturnsForbiddenWithoutTouchingData(int node)
        {
            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = node, Id = 1, Name = "X" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.SupportDataReadOnly, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.ReadOnlyList, ErrorCodes.Forbidden)]
        [InlineData(SupportDataSaveStatus.InUse, ErrorCodes.InternalServerError)]
        public async Task UpdateSupportDataAsync_OtherOutcomes_MapToTheirStatus(SupportDataSaveStatus status, long code)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 12, Name = "X" });

            Assert.Equal(code, result.StatusCode);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_UnknownOutcome_ReturnsInternalServerErrorWithSaveFailed()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 99 };

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 12, Name = "X" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 12, Name = "X" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 12, Name = "X" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_Done_ReturnsSuccess()
        {
            var key = new SupportDataKeyDTO { SupportDataId = 1, Id = 12 };

            var result = await Service().DeleteSupportDataAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NotFound);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_GlobalRole_ReturnsForbidden()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.SystemRole);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 1 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.SystemRoleReadOnly, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_RoleInUse_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 12 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.RoleInUse, result.StatusMessage);
            Assert.Equal("This Role Is In Use And Cannot Be Deleted.", result.StatusMessage);
        }

        [Theory]
        [InlineData((int)SupportDataNode.Designation)]
        [InlineData((int)SupportDataNode.EducationLevel)]
        [InlineData((int)SupportDataNode.Program)]
        [InlineData((int)SupportDataNode.MinistriesRole)]
        public async Task DeleteSupportDataAsync_GlobalLookupList_ReturnsForbiddenWithoutTouchingData(int node)
        {
            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = node, Id = 1 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(DioceseMessages.SupportDataReadOnly, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.ReadOnlyList, ErrorCodes.Forbidden)]
        [InlineData(SupportDataSaveStatus.NameExists, ErrorCodes.InternalServerError)]
        public async Task DeleteSupportDataAsync_OtherOutcomes_MapToTheirStatus(SupportDataSaveStatus status, long code)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 12 });

            Assert.Equal(code, result.StatusCode);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_UnknownOutcome_ReturnsInternalServerErrorWithDeleteFailed()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 99 };

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 12 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Row_IsDefaultFollowsIsSystem(bool isSystem)
        {
            Assert.Equal(isSystem, new SupportDataResult { IsSystem = isSystem }.IsDefault);
        }

        [Fact]
        public void Messages_AreTitleCaseSentencesEndingWithAPeriod()
        {
            string[] messages = [DioceseMessages.SupportDataNameExists, DioceseMessages.SupportDataReadOnly, DioceseMessages.SystemRoleReadOnly, DioceseMessages.RoleInUse, DioceseMessages.SupportDataNodeInvalid];

            foreach (string message in messages)
            {
                Assert.EndsWith(".", message);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(!char.IsLetter(word[0]) || char.IsUpper(word[0]), message));
            }
        }
    }
}
