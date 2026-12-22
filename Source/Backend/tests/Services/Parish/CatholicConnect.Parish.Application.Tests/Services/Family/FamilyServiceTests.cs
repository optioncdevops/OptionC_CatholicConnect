namespace CatholicConnect.Parish.Application.Tests.Services.Family
{
    /// <summary>
    /// Tests for <see cref="FamilyService"/>: every outcome of the list, read, options, household choices, add, update, bulk update and delete operations with
    /// its exact status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class FamilyServiceTests
    {
        private readonly FakeFamilyRepository _repository = new();
        private readonly RecordingLogger<FamilyService> _logger = new();

        private FamilyService Service(UserContextData? user = null)
        {
            return new FamilyService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        private static FamilySaveResult Outcome(FamilySaveStatus status)
        {
            return new FamilySaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetFamilyListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<FamilyBaseResult> { Items = [new FamilyBaseResult { Id = 3, Name = "The Smiths" }], TotalCount = 1 };
            var query = new FamilyQueryDTO();

            var result = await Service().GetFamilyListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFamilyListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetFamilyListAsync(new FamilyQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetFamilyListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFamilyListAsync(new FamilyQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetFamilyByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Family = new FamilyDetailResult();

            var result = await Service().GetFamilyByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Family, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFamilyByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetFamilyByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccess()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        /// <summary>The household choices answer the page of the repository for the query passed on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetHouseholdsAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Households = new PagedResult<FamilyHouseholdResult> { Items = [new FamilyHouseholdResult { Id = 2, Code = "H-002", Name = "North Block", AddressLine1 = "12 Main Street", City = "Springfield", StateId = 5, ZipCode = "62701", CountryId = 1 }], TotalCount = 1 };
            var query = new FamilyHouseholdQueryDTO { Search = "North" };

            var result = await Service().GetHouseholdsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Households, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>A request without a user is refused before any data is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetHouseholdsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetHouseholdsAsync(new FamilyHouseholdQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing read answers InternalServerError and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetHouseholdsAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetHouseholdsAsync(new FamilyHouseholdQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetFamilyHouseholdsFailed);
        }

        [Fact]
        public async Task AddFamilyAsync_NewRow_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new FamilySaveResult { Result = 41 };
            var input = new FamilyDTO { Name = "The Smiths" };

            var result = await Service().AddFamilyAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(FamilySaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.FamilyCodeExists)]
        [InlineData(FamilySaveStatus.LoginEmailExists, ErrorCodes.Conflict, ParishMessages.LoginEmailExists)]
        [InlineData(FamilySaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.FamilyEmailExists)]
        [InlineData(FamilySaveStatus.MemberCodeExists, ErrorCodes.Conflict, ParishMessages.MemberCodeExists)]
        [InlineData(FamilySaveStatus.MemberCodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.MemberCodeRequired)]
        [InlineData(FamilySaveStatus.PasswordRequired, ErrorCodes.UnprocessableEntity, ParishMessages.SignInDataRequired)]
        [InlineData(FamilySaveStatus.NoMember, ErrorCodes.UnprocessableEntity, ParishMessages.NoMember)]
        [InlineData(FamilySaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(FamilySaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(FamilySaveStatus.MissionParishInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid)]
        [InlineData(FamilySaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyCodeRequired)]
        [InlineData(FamilySaveStatus.HouseholdInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInvalid)]
        [InlineData(FamilySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddFamilyAsync_Refused_ReturnsTheStatusAndMessage(FamilySaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddFamilyAsync(new FamilyDTO { Name = "x" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddFamilyAsync(new FamilyDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddFamilyAsync(new FamilyDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(FamilySaveStatus.Done, ErrorCodes.Success, "Updated successfully.")]
        [InlineData(FamilySaveStatus.NotFound, ErrorCodes.NotFound, "No record found.")]
        [InlineData(FamilySaveStatus.EmailExists, ErrorCodes.Conflict, ParishMessages.FamilyEmailExists)]
        [InlineData(FamilySaveStatus.MissionParishInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid)]
        [InlineData(FamilySaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        [InlineData(FamilySaveStatus.StateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired)]
        [InlineData(FamilySaveStatus.HeadInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.HeadInvalid)]
        public async Task UpdateFamilyAsync_Outcome_ReturnsTheStatusAndMessage(FamilySaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);
            var input = new FamilyUpdateDTO { Id = 4 };

            var result = await Service().UpdateFamilyAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task BulkUpdateAsync_FamiliesChanged_ReturnsSuccessWithTheCount()
        {
            _repository.Outcome = new FamilySaveResult { Result = 7 };
            var input = new FamilyBulkUpdateDTO { FamilyIds = [1, 2], IsActive = false };

            var result = await Service().BulkUpdateAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(7, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(FamilySaveStatus.MissionParishInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid)]
        [InlineData(FamilySaveStatus.StateNotInCountry, ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry)]
        public async Task BulkUpdateAsync_Refused_ReturnsTheStatusAndMessage(FamilySaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().BulkUpdateAsync(new FamilyBulkUpdateDTO { FamilyIds = [1] });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(FamilySaveStatus.Done, ErrorCodes.Success, "Deleted successfully.")]
        [InlineData(FamilySaveStatus.NotFound, ErrorCodes.NotFound, "No record found.")]
        [InlineData(FamilySaveStatus.HasMembers, ErrorCodes.Conflict, ParishMessages.FamilyHasMembers)]
        public async Task DeleteFamilyAsync_Outcome_ReturnsTheStatusAndMessage(FamilySaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteFamilyAsync(4);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteFamilyAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetFamilyByIdAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetFamilyByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetFamilyByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFamilyByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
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
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateFamilyAsync(new FamilyUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateFamilyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateFamilyAsync(new FamilyUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task BulkUpdateAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).BulkUpdateAsync(new FamilyBulkUpdateDTO { FamilyIds = [1] });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task BulkUpdateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().BulkUpdateAsync(new FamilyBulkUpdateDTO { FamilyIds = [1] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteFamilyAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteFamilyAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }
    }
}
