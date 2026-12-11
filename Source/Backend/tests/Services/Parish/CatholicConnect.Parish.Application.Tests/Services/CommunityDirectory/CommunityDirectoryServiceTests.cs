namespace CatholicConnect.Parish.Application.Tests.Services.CommunityDirectory
{
    /// <summary>
    /// Tests for <see cref="CommunityDirectoryService"/>: every outcome of the read-only counts and the family, staff and ministry lists with its exact status code and
    /// message, the refusal without a user (the repository is not called) and the exception path.
    /// </summary>
    public class CommunityDirectoryServiceTests
    {
        private readonly FakeCommunityDirectoryRepository _repository = new();

        private CommunityDirectoryService Service(UserContextData? user = null)
        {
            return new CommunityDirectoryService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CommunityDirectoryService>.Instance);
        }

        [Fact]
        public async Task GetSummaryAsync_Counts_ReturnsSuccessWithTheCounts()
        {
            _repository.Summary = new CommunityDirectorySummaryResult { FamilyCount = 3, StaffCount = 2, CouncilCount = 1 };

            var result = await Service().GetSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
            Assert.Null(_repository.Received);
        }

        [Fact]
        public async Task GetSummaryAsync_NoRow_ReturnsZeroCounts()
        {
            var result = await Service().GetSummaryAsync();

            var counts = Assert.IsType<CommunityDirectorySummaryResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, counts.FamilyCount);
        }

        [Fact]
        public async Task GetSummaryAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetSummaryAsync();
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, anonymous.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var failed = await Service().GetSummaryAsync();
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        [Fact]
        public async Task GetFamilyListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CommunityDirectoryFamilyQueryDTO { Search = "Smi", Letter = "S" };
            _repository.Families = new PagedResult<CommunityDirectoryFamilyResult> { Items = [new CommunityDirectoryFamilyResult { Id = 1, Name = "Smith", MemberCount = 4 }], TotalCount = 1 };

            var result = await Service().GetFamilyListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Families, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task GetStaffListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CommunityDirectoryQueryDTO();
            _repository.Staff = new PagedResult<CommunityDirectoryStaffResult> { Items = [new CommunityDirectoryStaffResult { UserId = 5, Name = "Wilson, Mary" }], TotalCount = 1 };

            var result = await Service().GetStaffListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Staff, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task GetMinistryListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CommunityDirectoryMinistryQueryDTO { Kind = MinistryKind.Council };
            _repository.Ministries = new PagedResult<CommunityDirectoryMinistryResult> { Items = [new CommunityDirectoryMinistryResult { Id = 2, Kind = 2, Name = "Finance Council" }], TotalCount = 1 };

            var result = await Service().GetMinistryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Ministries, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task Lists_NoUser_ReturnUnAuthorizedWithoutCallingTheRepository()
        {
            var anonymous = Service(TestUsers.Anonymous());

            var families = await anonymous.GetFamilyListAsync(new CommunityDirectoryFamilyQueryDTO());
            var staff = await anonymous.GetStaffListAsync(new CommunityDirectoryQueryDTO());
            var ministries = await anonymous.GetMinistryListAsync(new CommunityDirectoryMinistryQueryDTO { Kind = MinistryKind.Association });

            Assert.Equal(ErrorCodes.UnAuthorized, families.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, staff.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, ministries.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Lists_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            var families = await Service().GetFamilyListAsync(new CommunityDirectoryFamilyQueryDTO());
            var staff = await Service().GetStaffListAsync(new CommunityDirectoryQueryDTO());
            var ministries = await Service().GetMinistryListAsync(new CommunityDirectoryMinistryQueryDTO { Kind = MinistryKind.Community });

            Assert.Equal(ErrorCodes.InternalServerError, families.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, staff.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, ministries.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, ministries.StatusMessage);
        }

        [Fact]
        public async Task TabReads_ReturnSuccessWithTheRepositoryData()
        {
            _repository.Councils = [new CommunityDirectoryCouncilResult { Id = 2, Name = "Pastoral Council", Members = [new CommunityDirectoryCouncilMemberResult { Id = 1, CouncilId = 2, Name = "Ann Kelly" }] }];
            _repository.Letters = ["J", "S"];

            var parish = await Service().GetParishAsync();
            var councils = await Service().GetCouncilsAsync();
            var meetings = await Service().GetMeetingsAsync();
            var schools = await Service().GetSchoolsAsync();
            var letters = await Service().GetLettersAsync();

            Assert.All([parish, councils, meetings, schools, letters], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.Same(_repository.Parish, parish.ResultData);
            Assert.Same(_repository.Councils, councils.ResultData);
            Assert.Same(_repository.Meetings, meetings.ResultData);
            Assert.Same(_repository.Schools, schools.ResultData);
            Assert.Same(_repository.Letters, letters.ResultData);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, letters.StatusMessage);
            Assert.Equal(5, _repository.Calls);
        }

        [Fact]
        public async Task SearchAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new CommunityDirectoryQueryDTO { Search = "john" };
            _repository.Hits = new PagedResult<CommunityDirectorySearchResult> { Items = [new CommunityDirectorySearchResult { ResultType = "family", Id = 1, Name = "Johnson" }], TotalCount = 1 };

            var result = await Service().SearchAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Hits, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task TabReads_NoUser_ReturnUnAuthorizedWithoutCallingTheRepository()
        {
            var anonymous = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await anonymous.GetParishAsync(), await anonymous.GetCouncilsAsync(), await anonymous.GetMeetingsAsync(), await anonymous.GetSchoolsAsync(), await anonymous.GetLettersAsync(), await anonymous.SearchAsync(new CommunityDirectoryQueryDTO())];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task TabReads_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            ResultArgs[] results = [await Service().GetParishAsync(), await Service().GetCouncilsAsync(), await Service().GetMeetingsAsync(), await Service().GetSchoolsAsync(), await Service().GetLettersAsync(), await Service().SearchAsync(new CommunityDirectoryQueryDTO())];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }
    }
}
