namespace CatholicConnect.Diocese.Application.Tests.Services.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishService"/>: every outcome of the parish screens with its status code and message, and the administrator
    /// password passed to the database (which encrypts it).
    /// </summary>
    public class ParishServiceTests
    {
        private readonly FakeParishRepository _repository = new();
        private readonly FakeLegacySyncQueueService _sync = new();
        private readonly FakeFileHandlerService _files = new();

        private ParishService Service(UserContextData? user = null)
        {
            return new ParishService(_repository, _files, user ?? TestUsers.SignedIn(), _sync, NullLogger<ParishService>.Instance);
        }

        [Fact]
        public async Task GetParishListAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetParishListAsync(new ParishQueryDTO { PageNumber = 2, PageSize = 25, VicariateId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<PagedResult<ParishBaseResult>>(result.ResultData).PageNumber);
        }

        [Fact]
        public async Task GetParishListAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetParishListAsync(new ParishQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetParishListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetParishListAsync(new ParishQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetParishByIdAsync_Found_ReturnsTheDetails()
        {
            _repository.Parish = new ParishDetailResult();

            var result = await Service().GetParishByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Parish, result.ResultData);
        }

        [Fact]
        public async Task GetParishByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetParishByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetParishByIdAsync(4)).StatusCode);
        }

        [Fact]
        public async Task GetParishOptionsAsync_SignedIn_ReturnsTheLists()
        {
            Assert.IsType<ParishOptionsResult>((await Service().GetParishOptionsAsync()).ResultData);
        }

        [Fact]
        public async Task GetParishOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetParishOptionsAsync()).StatusCode);
        }

        [Fact]
        public async Task AddParishAsync_NewId_ReturnsCreatedAndPassesThePasswordToTheDatabase()
        {
            _repository.AddResult = 12;

            var result = await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Equal("Adm1n!Password", _repository.ReceivedPassword);
        }

        [Fact]
        public async Task AddParishAsync_WithPastors_PassesThePastorsToTheDatabase()
        {
            _repository.AddResult = 12;

            var result = await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password", PastorId = 3, PastorIds = [4, 5] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal([4, 5], _repository.ReceivedPastorIds);
        }

        [Theory]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.Conflict, DioceseMessages.ParishCodeExists)]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, DioceseMessages.ParishEmailExists)]
        [InlineData(ParishSaveStatus.AdminEmailExists, ErrorCodes.Conflict, DioceseMessages.ParishAdminEmailExists)]
        [InlineData(ParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry)]
        [InlineData(ParishSaveStatus.InvalidParent, ErrorCodes.UnprocessableEntity, DioceseMessages.ParishVicariateInvalid)]
        [InlineData(ParishSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, DioceseMessages.ParishCodeRequired)]
        [InlineData(ParishSaveStatus.InvalidClergy, ErrorCodes.UnprocessableEntity, DioceseMessages.ParishClergyInvalid)]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddParishAsync_RefusedByTheProcedure_MapsToStatusAndMessage(ParishSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password" });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddParishAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AddParishAsync(new ParishDTO())).StatusCode);
        }

        [Fact]
        public async Task AddParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password" })).StatusCode);
        }

        [Fact]
        public async Task UpdateParishAsync_Done_SendsNoAdministratorPasswordToTheDatabase()
        {
            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(1, _repository.UpdateCalls);
            Assert.Null(_repository.ReceivedPassword);
        }

        [Fact]
        public void UpdateParishInput_CarriesNoAdministratorAccount()
        {
            string[] names = [.. typeof(ParishUpdateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.StartsWith("Admin", StringComparison.Ordinal) || name.Contains("Password", StringComparison.Ordinal));
            Assert.Contains(nameof(ParishDTO.AdminEmail), typeof(ParishDTO).GetProperties().Select(property => property.Name));
        }

        [Theory]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishSaveStatus.EmailExists, ErrorCodes.Conflict, DioceseMessages.ParishEmailExists)]
        [InlineData(ParishSaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry)]
        [InlineData(ParishSaveStatus.InvalidParent, ErrorCodes.UnprocessableEntity, DioceseMessages.ParishVicariateInvalid)]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ParishSaveStatus.AdminEmailExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(ParishSaveStatus.AdminPasswordRequired, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateParishAsync_ProcedureResult_MapsToStatusAndMessage(ParishSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 4 });

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 4 })).StatusCode);
        }

        [Theory]
        [InlineData(ParishSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(ParishSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishSaveStatus.HasMissionParishes, ErrorCodes.Conflict, DioceseMessages.ParishHasMissionParishes)]
        [InlineData(ParishSaveStatus.InCluster, ErrorCodes.Conflict, DioceseMessages.ParishInCluster)]
        [InlineData(ParishSaveStatus.HasFamilies, ErrorCodes.Conflict, DioceseMessages.ParishHasFamilies)]
        [InlineData(ParishSaveStatus.HasInstitutions, ErrorCodes.Conflict, DioceseMessages.ParishHasInstitutions)]
        [InlineData(ParishSaveStatus.CodeExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteParishAsync_ProcedureResult_MapsToStatusAndMessage(ParishSaveStatus status, int expectedCode, string expectedMessage)
        {
            _repository.Status = status;

            var result = await Service().DeleteParishAsync(4);

            Assert.Equal(expectedCode, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteParishAsync_NoUser_ReturnsUnAuthorized()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteParishAsync(4)).StatusCode);
        }

        [Fact]
        public async Task DeleteParishAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteParishAsync(4)).StatusCode);
        }

        [Fact]
        public async Task AddParishAsync_NewId_CopiesTheNewParishToTheLegacySystem()
        {
            _repository.AddResult = 42;

            var result = await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("EnqueueAsync:Parish:42", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task AddParishAsync_LegacyFailure_StillReturnsCreated()
        {
            _repository.AddResult = 42;
            _sync.Result = false;

            var result = await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task AddParishAsync_Refused_DoesNotCallTheLegacySystem()
        {
            _repository.AddResult = (int)ParishSaveStatus.CodeExists;

            _ = await Service().AddParishAsync(new ParishDTO { AdminPassword = "Adm1n!Password" });

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task UpdateParishAsync_Done_RetriesTheLegacyLink()
        {
            _repository.Status = ParishSaveStatus.Done;

            var result = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("EnqueueAsync:Parish:5", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task UpdateParishAsync_NotFound_DoesNotCallTheLegacySystem()
        {
            _repository.Status = ParishSaveStatus.NotFound;

            _ = await Service().UpdateParishAsync(new ParishUpdateDTO { Id = 5 });

            Assert.Empty(_sync.Calls);
        }

        [Fact]
        public async Task DeleteParishAsync_Done_DeletesTheLegacyParishAndAFailureKeepsTheAnswer()
        {
            _repository.Status = ParishSaveStatus.Done;
            _sync.Result = false;

            var result = await Service().DeleteParishAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("EnqueueAsync:ParishDelete:5", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task DeleteParishAsync_HasMissionParishes_DoesNotCallTheLegacySystem()
        {
            _repository.Status = ParishSaveStatus.HasMissionParishes;

            _ = await Service().DeleteParishAsync(5);

            Assert.Empty(_sync.Calls);
        }
    }
}
