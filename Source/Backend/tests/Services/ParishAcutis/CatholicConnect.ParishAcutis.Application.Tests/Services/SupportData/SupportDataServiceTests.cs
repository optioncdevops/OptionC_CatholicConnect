namespace CatholicConnect.ParishAcutis.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for <see cref="SupportDataService"/>: every outcome of the list, read, country options, add, update and delete operations with its exact
    /// status code and message per node, the unauthenticated refusal and the exception path.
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
            _repository.Page = new PagedResult<SupportDataResult> { Items = [new SupportDataResult { Id = 3, Name = "Pastor", IsSystem = true }], TotalCount = 1 };
            var query = new SupportDataQueryDTO { SupportDataId = 1 };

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
            _repository.Row = new SupportDataEditResult { Id = 3, Name = "Spain" };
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
        public async Task GetCountryOptionListAsync_Countries_ReturnsSuccessWithTheList()
        {
            _repository.Countries = [new SupportDataBaseResult { Id = 1, Name = "United States" }];

            var result = await Service().GetCountryOptionListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Countries, result.ResultData);
        }

        [Fact]
        public async Task GetCountryOptionListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCountryOptionListAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCountryOptionListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCountryOptionListAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_NewRow_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 41 };
            var input = new SupportDataDTO { SupportDataId = 1, Name = "Deacon" };

            var result = await Service().AddSupportDataAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1, "Diocese Role Already Exists.")]
        [InlineData(2, "Parish Role Already Exists.")]
        [InlineData(3, "Country Already Exists.")]
        [InlineData(4, "State Already Exists In This Country.")]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflictWithTheNodeMessage(int node, string message)
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = node, Name = "x", CountryId = 1 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddSupportDataAsync_InvalidCountry_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InvalidCountry);

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = 4, Name = "x", CountryId = 999 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CountryInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task AddSupportDataAsync_UnexpectedStatus_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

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
            var input = new SupportDataUpdateDTO { SupportDataId = 3, Id = 5, Name = "Spain" };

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

        [Theory]
        [InlineData(1, "Diocese Role Already Exists.")]
        [InlineData(2, "Parish Role Already Exists.")]
        [InlineData(3, "Country Already Exists.")]
        [InlineData(4, "State Already Exists In This Country.")]
        public async Task UpdateSupportDataAsync_NameExists_ReturnsConflictWithTheNodeMessage(int node, string message)
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = node, Id = 5, Name = "x", CountryId = 1 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_SystemRole_ReturnsForbiddenWithTheReadOnlyMessage()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.SystemRole);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 6, Name = "x" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SystemRoleReadOnly, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_OtherRoleType_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.OtherRoleType);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 1, Id = 22, Name = "x" });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RoleOtherType, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_InvalidCountry_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InvalidCountry);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 4, Id = 3, Name = "x", CountryId = 999 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CountryInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateSupportDataAsync_StateInUseMovesCountry_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.CountryLocked);

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = 4, Id = 3, Name = "x", CountryId = 2 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.StateCountryLocked, result.StatusMessage);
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

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 1, Id = 6 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.SystemRoleReadOnly, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_OtherRoleType_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.OtherRoleType);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = 2, Id = 22 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RoleOtherType, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, "This Role Is In Use And Cannot Be Deleted.")]
        [InlineData(2, "This Role Is In Use And Cannot Be Deleted.")]
        [InlineData(3, "This Country Is In Use And Cannot Be Deleted.")]
        [InlineData(4, "This State Is In Use And Cannot Be Deleted.")]
        public async Task DeleteSupportDataAsync_InUse_ReturnsConflictWithTheNodeMessage(int node, string message)
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.InUse);

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = node, Id = 9 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteSupportDataAsync_UnexpectedStatus_ReturnsDeleteFailed()
        {
            _repository.Outcome = Outcome(SupportDataSaveStatus.NameExists);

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

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSupportDataListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSupportDataByIdAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddSupportDataAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateSupportDataAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().DeleteSupportDataAsync(null!));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public async Task UpdateAndDeleteSupportDataAsync_Done_Return200ForEveryNode(int node)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)SupportDataSaveStatus.Done };

            var updated = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = node, Id = 5, Name = "Name", CountryId = 1 });
            var deleted = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = node, Id = 5 });

            Assert.Equal(ErrorCodes.Success, updated.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, updated.StatusMessage);
            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
        }
    }
}
