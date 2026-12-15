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
            _repository.Ministries = new PagedResult<CommunityDirectoryMinistryResult> { Items = [new CommunityDirectoryMinistryResult { Id = 2, Kind = 2, Name = "Finance Council", LeaderUserId = 41 }], TotalCount = 1 };

            var result = await Service().GetMinistryListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Ministries, result.ResultData);
            Assert.Equal(41, Assert.Single(Assert.IsType<PagedResult<CommunityDirectoryMinistryResult>>(result.ResultData).Items).LeaderUserId);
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

        [Fact]
        public async Task GetMyListingAsync_Family_ReturnsSuccessWithTheChoices()
        {
            _repository.Listing = new CommunityDirectoryListingResult { FamilyId = 7, FamilyName = "Carter", IsListed = true, ShowEmail = true };

            var result = await Service().GetMyListingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Listing, result.ResultData);
        }

        [Fact]
        public async Task GetMyListingAsync_NoFamily_ReturnsSuccessWithoutData()
        {
            var result = await Service().GetMyListingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task SaveMyListingAsync_Saved_ReturnsUpdatedSuccessfullyAndPassesTheSwitches()
        {
            var input = new CommunityDirectoryListingDTO { IsListed = true, ShowPhone = true, AllowMessages = false };

            var result = await Service().SaveMyListingAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.Received);
        }

        [Fact]
        public async Task SaveMyListingAsync_NoFamily_ReturnsForbiddenWithTheMessage()
        {
            _repository.SaveResult = 0;

            var result = await Service().SaveMyListingAsync(new CommunityDirectoryListingDTO { IsListed = true });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ParishMessages.CommunityDirectoryListingNoFamily, result.StatusMessage);
        }

        [Fact]
        public async Task ListingCalls_NoUserOrThrows_ReturnUnAuthorizedOrInternalServerError()
        {
            var anonymous = Service(TestUsers.Anonymous());
            ResultArgs[] refused = [await anonymous.GetMyListingAsync(), await anonymous.SaveMyListingAsync(new CommunityDirectoryListingDTO())];
            Assert.All(refused, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            ResultArgs[] failed = [await Service().GetMyListingAsync(), await Service().SaveMyListingAsync(new CommunityDirectoryListingDTO())];
            Assert.All(failed, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(failed, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task GetContactListAsync_Topics_ReturnsSuccessWithTheRows()
        {
            _repository.Contacts = [new DirectoryContactListResult { Id = 1, Topic = "Baptism", ContactName = "Office", CanMessage = true }];

            var result = await Service().GetContactListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Contacts, result.ResultData);
        }

        [Fact]
        public async Task GetContactByIdAsync_FoundOrNot_ReturnsSuccessOrNotFound()
        {
            _repository.Contact = new DirectoryContactResult { Id = 4, Topic = "Giving", ContactName = "Robert" };
            var found = await Service().GetContactByIdAsync(new DirectoryContactKeyDTO { Id = 4 });
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Contact, found.ResultData);
            Assert.Equal(4, _repository.Received);

            _repository.Contact = null;
            var missing = await Service().GetContactByIdAsync(new DirectoryContactKeyDTO { Id = 5 });
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        [Fact]
        public async Task GetContactOptionListAsync_People_ReturnsSuccessWithThePeople()
        {
            _repository.ContactOptions = [new DirectoryContactOptionResult { Id = 9, Name = "Fr. Larry", RoleName = "Parish Priest" }];

            var result = await Service().GetContactOptionListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.ContactOptions, result.ResultData);
        }

        [Fact]
        public async Task AddContactAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.ContactResult = 12;
            var input = new DirectoryContactDTO { Topic = "Baptism", ContactName = "Office" };

            var result = await Service().AddContactAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.Received);
        }

        [Theory]
        [InlineData(-1, ErrorCodes.Conflict, ParishMessages.DirectoryContactTopicExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, ParishMessages.DirectoryContactLimitReached)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, ParishMessages.DirectoryContactMessageUserInvalid)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddContactAsync_Refused_ReturnsTheMappedStatus(int outcome, int statusCode, string message)
        {
            _repository.ContactResult = outcome;

            var result = await Service().AddContactAsync(new DirectoryContactDTO { Topic = "Baptism", ContactName = "Office" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, ParishMessages.DirectoryContactTopicExists)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, ParishMessages.DirectoryContactMessageUserInvalid)]
        public async Task UpdateContactAsync_Outcomes_ReturnTheMappedStatus(int outcome, int statusCode, string message)
        {
            _repository.ContactResult = outcome;

            var result = await Service().UpdateContactAsync(new DirectoryContactUpdateDTO { Id = 3, Topic = "Baptism", ContactName = "Office" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteContactAsync_Outcomes_ReturnTheMappedStatus(int outcome, int statusCode, string message)
        {
            _repository.ContactResult = outcome;

            var result = await Service().DeleteContactAsync(new DirectoryContactKeyDTO { Id = 3 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(3, _repository.Received);
        }

        [Fact]
        public async Task ContactCalls_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            ResultArgs[] results = [await Service().GetContactListAsync(), await Service().GetContactByIdAsync(new DirectoryContactKeyDTO { Id = 1 }), await Service().GetContactOptionListAsync(),
                await Service().AddContactAsync(new DirectoryContactDTO()), await Service().UpdateContactAsync(new DirectoryContactUpdateDTO { Id = 1 }), await Service().DeleteContactAsync(new DirectoryContactKeyDTO { Id = 1 })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task ExpressInterestAsync_Sent_ReturnsCreatedWithTheConversationId()
        {
            _repository.ContactResult = 31;
            var input = new MinistryInterestDTO { Kind = MinistryKind.Association, MinistryId = 4, Note = "Weekday mornings" };

            var result = await Service().ExpressInterestAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishMessages.MinistryInterestSent, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.Same(input, _repository.Received);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, ParishMessages.MinistryInterestExists)]
        [InlineData(-2, ErrorCodes.Conflict, ParishMessages.MinistryInterestAlreadyServing)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ExpressInterestAsync_Refused_ReturnsTheMappedStatus(int outcome, int statusCode, string message)
        {
            _repository.ContactResult = outcome;

            var result = await Service().ExpressInterestAsync(new MinistryInterestDTO { Kind = MinistryKind.Community, MinistryId = 4 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ExpressInterestAsync_NoUser_ReturnsUnauthorizedWithoutTouchingData()
        {
            var result = await Service(TestUsers.Anonymous()).ExpressInterestAsync(new MinistryInterestDTO { Kind = MinistryKind.Association, MinistryId = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ExpressInterestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ExpressInterestAsync(new MinistryInterestDTO { Kind = MinistryKind.Association, MinistryId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
