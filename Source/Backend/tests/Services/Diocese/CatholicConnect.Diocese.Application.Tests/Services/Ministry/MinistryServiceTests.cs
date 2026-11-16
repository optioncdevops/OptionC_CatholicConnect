namespace CatholicConnect.Diocese.Application.Tests.Services.Ministry
{
    /// <summary>
    /// Tests for <see cref="MinistryService"/> and <see cref="MinistryStatusMap"/>: the kind reaches the repository, a signed-in user is required, each outcome of the procedure
    /// becomes the right status and message, and an exception is logged and answered as 500. The theories run the same checks for every kind.
    /// </summary>
    public class MinistryServiceTests
    {
        private readonly FakeMinistryRepository _repository = new();

        /// <summary>Gets every kind of body.</summary>
        public static TheoryData<MinistryKind> Kinds { get; } = [MinistryKind.Association, MinistryKind.Council, MinistryKind.Commission, MinistryKind.Community];

        private MinistryService Service(UserContextData? user = null)
        {
            return new MinistryService(_repository, user ?? TestUsers.SignedIn(), NullLogger<MinistryService>.Instance);
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task GetMinistryListAsync_SignedIn_PassesTheKindAndReturnsThePage(MinistryKind kind)
        {
            var result = await Service().GetMinistryListAsync(kind, new MinistryQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(kind, _repository.LastKind);
            var page = Assert.IsType<PagedResult<MinistrySummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
        }

        [Fact]
        public async Task GetMinistryListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMinistryListAsync(MinistryKind.Council, new MinistryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMinistryListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMinistryListAsync(MinistryKind.Council, new MinistryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMinistryByIdAsync_Found_ReturnsTheBody()
        {
            _repository.Ministry = new MinistryResult { Id = 5 };

            var result = await Service().GetMinistryByIdAsync(MinistryKind.Commission, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Ministry, result.ResultData);
            Assert.Equal(MinistryKind.Commission, _repository.LastKind);
        }

        [Fact]
        public async Task GetMinistryByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetMinistryByIdAsync(MinistryKind.Commission, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetMinistryByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMinistryByIdAsync(MinistryKind.Council, 5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMinistryByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMinistryByIdAsync(MinistryKind.Council, 5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetMinistryOptionsAsync_SignedIn_ReturnsTheLists()
        {
            var result = await Service().GetMinistryOptionsAsync(MinistryKind.Association, new MinistryPersonQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<MinistryOptionsResult>(result.ResultData);
            Assert.Equal(MinistryKind.Association, _repository.LastKind);
        }

        [Fact]
        public async Task GetMinistryOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMinistryOptionsAsync(MinistryKind.Association, new MinistryPersonQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMinistryOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMinistryOptionsAsync(MinistryKind.Association, new MinistryPersonQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task AddMinistryAsync_NewId_ReturnsCreatedWithTheId(MinistryKind kind)
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = 9 };
            var input = new MinistryDTO { Name = "Council" };

            var result = await Service().AddMinistryAsync(kind, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Equal(kind, _repository.LastKind);
            Assert.Same(input, _repository.LastInput);
        }

        [Theory]
        [InlineData(MinistryKind.Association, "Association Name Already Exists.")]
        [InlineData(MinistryKind.Council, "Council Name Already Exists.")]
        [InlineData(MinistryKind.Commission, "Commission Name Already Exists.")]
        [InlineData(MinistryKind.Community, "Community Name Already Exists.")]
        public async Task AddMinistryAsync_NameExists_ReturnsConflictNamingTheKind(MinistryKind kind, string message)
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NameExists };

            var result = await Service().AddMinistryAsync(kind, new MinistryDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(MinistrySaveStatus.PersonInvalid, "Member 2 Is Not An Active Person Of This Diocese Or Is Not Allowed Here.")]
        [InlineData(MinistrySaveStatus.RoleInvalid, "Member 2 Has An Invalid Role.")]
        [InlineData(MinistrySaveStatus.JoinedBeforeEstablished, "Member 2: Date Of Joining Is Before The Establishment Date.")]
        [InlineData(MinistrySaveStatus.ExitBeforeJoining, "Member 2: Date Of Exit Is Before The Date Of Joining.")]
        [InlineData(MinistrySaveStatus.ExitInvalid, "Member 2: The Exit Status And The Date Of Exit Do Not Match.")]
        [InlineData(MinistrySaveStatus.MemberRepeated, "Member 2 Repeats A Person And Role Already In This List.")]
        public async Task AddMinistryAsync_MemberRuleBroken_ReturnsUnprocessableNamingTheRow(MinistrySaveStatus status, string message)
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)status, ErrorRow = 2 };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddMinistryAsync_MemberNotOfBody_ReturnsUnprocessable()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.MemberNotOfBody };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.MinistryMemberNotOfBody, result.StatusMessage);
        }

        [Fact]
        public async Task AddMinistryAsync_Collided_ReturnsConflict()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.Collided };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.MinistryCollided, result.StatusMessage);
        }

        [Fact]
        public async Task AddMinistryAsync_BodyInactive_ReturnsUnprocessable()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.BodyInactive };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.MinistryBodyInactive, result.StatusMessage);
        }

        [Fact]
        public async Task AddMinistryAsync_ProcedureAnswersNotFound_ReturnsNotFound()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NotFound };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task AddMinistryAsync_UnknownCode_ReturnsInternalServerError()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = -123 };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddMinistryAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddMinistryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddMinistryAsync(MinistryKind.Council, new MinistryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMinistryAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().UpdateMinistryAsync(MinistryKind.Community, new MinistryUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(MinistryKind.Community, _repository.LastKind);
        }

        [Fact]
        public async Task UpdateMinistryAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NotFound };

            var result = await Service().UpdateMinistryAsync(MinistryKind.Community, new MinistryUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMinistryAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NameExists };

            var result = await Service().UpdateMinistryAsync(MinistryKind.Community, new MinistryUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("Community Name Already Exists.", result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMinistryAsync_MemberRuleBroken_ReturnsUnprocessableNamingTheRow()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.PersonInvalid, ErrorRow = 4 };

            var result = await Service().UpdateMinistryAsync(MinistryKind.Association, new MinistryUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Contains("Member 4", result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMinistryAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateMinistryAsync(MinistryKind.Council, new MinistryUpdateDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateMinistryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateMinistryAsync(MinistryKind.Council, new MinistryUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteMinistryAsync_Done_ReturnsDeletedSuccessfully()
        {
            var result = await Service().DeleteMinistryAsync(MinistryKind.Commission, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(MinistryKind.Commission, _repository.LastKind);
        }

        [Fact]
        public async Task DeleteMinistryAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NotFound };

            var result = await Service().DeleteMinistryAsync(MinistryKind.Commission, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMinistryAsync_UnknownCode_ReturnsDeleteFailed()
        {
            _repository.Outcome = new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NameExists };

            var result = await Service().DeleteMinistryAsync(MinistryKind.Commission, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMinistryAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteMinistryAsync(MinistryKind.Council, 7);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteMinistryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteMinistryAsync(MinistryKind.Council, 7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(MinistryKind.Association, "Association")]
        [InlineData(MinistryKind.Council, "Council")]
        [InlineData(MinistryKind.Commission, "Commission")]
        [InlineData(MinistryKind.Community, "Community")]
        [InlineData((MinistryKind)99, "Record")]
        public void KindNames_NameEachKind(MinistryKind kind, string name)
        {
            Assert.Equal(name, MinistryKindNames.Of(kind));
        }

        [Fact]
        public void StatusMap_DescribeAdd_ZeroIsNotFoundAndNegativeIsARefusal()
        {
            Assert.Equal(ErrorCodes.NotFound, MinistryStatusMap.DescribeAdd(MinistryKind.Council, new MinistryOutcomeResult { Result = 0 }).StatusCode);
            Assert.Equal(ErrorCodes.Conflict, MinistryStatusMap.DescribeAdd(MinistryKind.Council, new MinistryOutcomeResult { Result = -99 }).StatusCode);
            Assert.Equal(ErrorCodes.Created, MinistryStatusMap.DescribeAdd(MinistryKind.Council, new MinistryOutcomeResult { Result = 4 }).StatusCode);
        }
    }
}
