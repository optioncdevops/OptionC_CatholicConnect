namespace CatholicConnect.Diocese.Application.Tests.Services.MinistryGroup
{
    /// <summary>
    /// Tests for <see cref="MinistryGroupService"/>: every outcome of the Groups pages with its status code and message. The pages are read only and the person is the signed-in user.
    /// </summary>
    public class MinistryGroupServiceTests
    {
        private readonly FakeMinistryGroupRepository _repository = new();

        private MinistryGroupService Service(UserContextData? user = null)
        {
            return new MinistryGroupService(_repository, user ?? TestUsers.SignedIn(), NullLogger<MinistryGroupService>.Instance);
        }

        [Fact]
        public async Task GetMyGroupsAsync_SignedIn_ReturnsThePageAsGiven()
        {
            var result = await Service().GetMyGroupsAsync(new MinistryGroupQueryDTO { PageNumber = 3, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<MinistryGroupSummaryResult>>(result.ResultData);
            Assert.Equal((3, 25), (page.PageNumber, page.PageSize));
        }

        [Fact]
        public async Task GetMyGroupsAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetMyGroupsAsync(new MinistryGroupQueryDTO());
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, anonymous.StatusMessage);
            Assert.Equal(0, _repository.Calls);

            _repository.Throws = true;
            var failed = await Service().GetMyGroupsAsync(new MinistryGroupQueryDTO());
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        [Fact]
        public async Task GetGroupAsync_FoundOrNot()
        {
            _repository.Group = new MinistryGroupResult { Id = 5, Kind = 2, CanEdit = true };
            var found = await Service().GetGroupAsync(5);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Group, found.ResultData);

            _repository.Group = null;
            var missing = await Service().GetGroupAsync(5);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
        }

        [Fact]
        public async Task GetGroupAsync_NoUserOrThrows_ReturnsTheRightFailure()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetGroupAsync(5)).StatusCode);
            Assert.Equal(0, _repository.Calls);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetGroupAsync(5)).StatusCode);
        }

        [Fact]
        public async Task GetMembersAsync_ReturnsThePageAndPassesTheQuery()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5, PageNumber = 2, PageSize = 20 };

            var result = await Service().GetMembersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<MinistryGroupMemberResult>>(result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetActivitiesAsync_ReturnsThePageAndPassesTheQuery()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5 };

            var result = await Service().GetActivitiesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<ActivitySummaryResult>>(result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetMeetingsAsync_ReturnsThePageAndPassesTheQuery()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5 };

            var result = await Service().GetMeetingsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PagedResult<MinistryGroupMeetingResult>>(result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task DetailPages_NoUserOrThrows_ReturnTheRightFailure()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5 };
            var anonymous = Service(TestUsers.Anonymous());

            Assert.Equal(ErrorCodes.UnAuthorized, (await anonymous.GetMembersAsync(query)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await anonymous.GetActivitiesAsync(query)).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await anonymous.GetMeetingsAsync(query)).StatusCode);
            Assert.Equal(0, _repository.Calls);

            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMembersAsync(query)).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetActivitiesAsync(query)).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMeetingsAsync(query)).StatusCode);
        }
    }
}
