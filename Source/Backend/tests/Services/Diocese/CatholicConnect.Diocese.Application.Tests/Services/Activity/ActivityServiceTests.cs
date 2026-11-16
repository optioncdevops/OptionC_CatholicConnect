namespace CatholicConnect.Diocese.Application.Tests.Services.Activity
{
    /// <summary>
    /// Tests for <see cref="ActivityService"/> and <see cref="ActivityStatusMap"/>: every outcome of the activity screens with its status code and message, and that the owner kind of the
    /// controller reaches the repository unchanged.
    /// </summary>
    public class ActivityServiceTests
    {
        private readonly FakeActivityRepository _repository = new();

        private ActivityService Service(UserContextData? user = null)
        {
            return new ActivityService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ActivityService>.Instance);
        }

        /// <summary>Gets every owner kind.</summary>
        public static TheoryData<ActivityOwnerKind> Kinds { get; } = [ActivityOwnerKind.Association, ActivityOwnerKind.Council, ActivityOwnerKind.Commission, ActivityOwnerKind.Community, ActivityOwnerKind.Program];

        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task GetActivityListAsync_PassesTheOwnerKindAndReturnsThePage(ActivityOwnerKind kind)
        {
            var result = await Service().GetActivityListAsync(kind, new ActivityQueryDTO { OwnerId = 4, PageNumber = 2, PageSize = 20 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<ActivitySummaryResult>>(result.ResultData);
            Assert.Equal(2, page.PageNumber);
            Assert.Equal(kind, _repository.LastKind);
        }

        [Fact]
        public async Task GetActivityListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetActivityListAsync(ActivityOwnerKind.Council, new ActivityQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetActivityListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetActivityListAsync(ActivityOwnerKind.Council, new ActivityQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetActivityByIdAsync_Found_ReturnsTheActivity()
        {
            _repository.Activity = new ActivityResult { Id = 5 };

            var result = await Service().GetActivityByIdAsync(ActivityOwnerKind.Program, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Activity, result.ResultData);
            Assert.Equal(ActivityOwnerKind.Program, _repository.LastKind);
        }

        [Fact]
        public async Task GetActivityByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetActivityByIdAsync(ActivityOwnerKind.Council, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetActivityByIdAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetActivityByIdAsync(ActivityOwnerKind.Council, 5)).StatusCode);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetActivityByIdAsync(ActivityOwnerKind.Council, 5)).StatusCode);
        }

        [Fact]
        public async Task GetActivityOptionsAsync_OwnerFound_ReturnsTheLists()
        {
            var result = await Service().GetActivityOptionsAsync(ActivityOwnerKind.Commission, new ActivityPersonQueryDTO { OwnerId = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(ActivityOwnerKind.Commission, _repository.LastKind);
        }

        [Fact]
        public async Task GetActivityOptionsAsync_OwnerNotFound_ReturnsNotFoundWithoutData()
        {
            _repository.Options = new ActivityOptionsResult();

            var result = await Service().GetActivityOptionsAsync(ActivityOwnerKind.Commission, new ActivityPersonQueryDTO { OwnerId = 4 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetActivityOptionsAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetActivityOptionsAsync(ActivityOwnerKind.Council, new ActivityPersonQueryDTO())).StatusCode);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetActivityOptionsAsync(ActivityOwnerKind.Council, new ActivityPersonQueryDTO())).StatusCode);
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task AddActivityAsync_Saved_ReturnsCreatedWithTheNewIdAndTheOwnerKind(ActivityOwnerKind kind)
        {
            _repository.AddResult = 12;
            var input = new ActivityDTO { OwnerId = 4 };

            var result = await Service().AddActivityAsync(kind, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Equal(kind, _repository.LastKind);
            Assert.Same(input, _repository.LastInput);
        }

        [Theory]
        [InlineData(ActivitySaveStatus.TitleExists, ErrorCodes.Conflict)]
        [InlineData(ActivitySaveStatus.OwnerInactive, ErrorCodes.UnprocessableEntity)]
        [InlineData(ActivitySaveStatus.StartedBeforeEstablished, ErrorCodes.UnprocessableEntity)]
        [InlineData(ActivitySaveStatus.NoOrganizer, ErrorCodes.UnprocessableEntity)]
        [InlineData(ActivitySaveStatus.OrganizerInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(ActivitySaveStatus.NotFound, ErrorCodes.NotFound)]
        public async Task AddActivityAsync_Refused_MapsTheStatusAndLeavesNoData(ActivitySaveStatus status, int expected)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddActivityAsync(ActivityOwnerKind.Council, new ActivityDTO());

            Assert.Equal(expected, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddActivityAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).AddActivityAsync(ActivityOwnerKind.Council, new ActivityDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().AddActivityAsync(ActivityOwnerKind.Council, new ActivityDTO())).StatusCode);
        }

        [Fact]
        public async Task UpdateActivityAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var input = new ActivityUpdateDTO { Id = 5 };

            var result = await Service().UpdateActivityAsync(ActivityOwnerKind.Community, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(ActivityOwnerKind.Community, _repository.LastKind);
            Assert.Same(input, _repository.LastInput);
        }

        [Theory]
        [InlineData(ActivitySaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(ActivitySaveStatus.TitleExists, ErrorCodes.Conflict)]
        [InlineData(ActivitySaveStatus.OwnerInactive, ErrorCodes.UnprocessableEntity)]
        [InlineData(ActivitySaveStatus.OrganizerInvalid, ErrorCodes.UnprocessableEntity)]
        public async Task UpdateActivityAsync_Refused_MapsTheStatus(ActivitySaveStatus status, int expected)
        {
            _repository.Status = status;

            var result = await Service().UpdateActivityAsync(ActivityOwnerKind.Council, new ActivityUpdateDTO { Id = 5 });

            Assert.Equal(expected, result.StatusCode);
        }

        [Fact]
        public async Task UpdateActivityAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UpdateActivityAsync(ActivityOwnerKind.Council, new ActivityUpdateDTO())).StatusCode);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateActivityAsync(ActivityOwnerKind.Council, new ActivityUpdateDTO { Id = 5 })).StatusCode);
        }

        [Fact]
        public async Task DeleteActivityAsync_Done_ReturnsDeletedSuccessfully()
        {
            var result = await Service().DeleteActivityAsync(ActivityOwnerKind.Association, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(ActivityOwnerKind.Association, _repository.LastKind);
        }

        [Theory]
        [InlineData(ActivitySaveStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(ActivitySaveStatus.OwnerInactive, ErrorCodes.UnprocessableEntity)]
        public async Task DeleteActivityAsync_Refused_MapsTheStatus(ActivitySaveStatus status, int expected)
        {
            _repository.Status = status;

            var result = await Service().DeleteActivityAsync(ActivityOwnerKind.Council, 5);

            Assert.Equal(expected, result.StatusCode);
        }

        [Fact]
        public async Task DeleteActivityAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DeleteActivityAsync(ActivityOwnerKind.Council, 5)).StatusCode);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteActivityAsync(ActivityOwnerKind.Council, 5)).StatusCode);
        }

        [Theory]
        [InlineData(ActivitySaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(ActivitySaveStatus.TitleExists, ErrorCodes.Conflict, "Activity Title Already Exists On That Day.")]
        [InlineData(ActivitySaveStatus.OwnerInactive, ErrorCodes.UnprocessableEntity, "The Activities Of An Inactive Body Cannot Be Changed.")]
        [InlineData(ActivitySaveStatus.StartedBeforeEstablished, ErrorCodes.UnprocessableEntity, "Activity Cannot Start Before The Establishment Date.")]
        [InlineData(ActivitySaveStatus.NoOrganizer, ErrorCodes.UnprocessableEntity, "At Least One Person Must Head The Activity.")]
        [InlineData(ActivitySaveStatus.OrganizerInvalid, ErrorCodes.UnprocessableEntity, "A Person Chosen To Head The Activity Is Not Allowed.")]
        public void StatusMap_Refusal_HasTheStatusAndTheTitleCaseMessage(ActivitySaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = ActivityStatusMap.Refusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        [Fact]
        public void StatusMap_Refusal_DoneAndUnknownAreServerFailures()
        {
            Assert.Equal(ErrorCodes.InternalServerError, ActivityStatusMap.Refusal(ActivitySaveStatus.Done).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, ActivityStatusMap.Refusal((ActivitySaveStatus)(-55)).StatusCode);
        }

        [Fact]
        public void StatusMap_DescribeAdd_PositiveIsCreated()
        {
            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), ActivityStatusMap.DescribeAdd(3));
        }

        [Fact]
        public void StatusMap_DescribeDeleteAndUpdate_DoneIsSuccess()
        {
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), ActivityStatusMap.DescribeDelete(ActivitySaveStatus.Done));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), ActivityStatusMap.DescribeUpdate(ActivitySaveStatus.Done));
        }
    }
}
