namespace CatholicConnect.Event.Application.Tests.Services.RoleRight
{
    /// <summary>
    /// Tests for <see cref="RoleRightService"/>: every outcome of the three operations with its exact status code and message, the lock-out guard,
    /// the unauthenticated refusal and the exception path.
    /// </summary>
    public class RoleRightServiceTests
    {
        private readonly FakeRoleRightRepository _repository = new();

        private RoleRightService Service(UserContextData? user = null)
        {
            return new RoleRightService(_repository, user ?? TestUsers.SignedIn(), NullLogger<RoleRightService>.Instance);
        }

        private static RoleRightDTO Body(int roleId, int roleRightsAccess)
        {
            return new RoleRightDTO { RoleId = roleId, Rights = [new RoleRightItemDTO { FeatureId = (int)EventFeature.RoleRights, AccessRight = roleRightsAccess }, new RoleRightItemDTO { FeatureId = (int)EventFeature.Events, AccessRight = 0 }] };
        }

        [Fact]
        public async Task GetRoleRightRolesAsync_ReturnsSuccessWithTheRoles()
        {
            _repository.Roles = [new RoleRightRoleResult { RoleId = 2, RoleName = "Event Manager" }];

            var result = await Service().GetRoleRightRolesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Roles, result.ResultData);
        }

        [Fact]
        public async Task GetRoleRightRolesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleRightRolesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRoleRightRolesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleRightRolesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRoleRightsAsync_Found_ReturnsSuccessWithThePages()
        {
            _repository.Pages = [new RoleRightResult { FeatureId = 3, Title = "Events", AccessRight = 1 }];

            var result = await Service().GetRoleRightsAsync(new RoleRightQueryDTO { RoleId = 2 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Pages, result.ResultData);
        }

        [Fact]
        public async Task GetRoleRightsAsync_NoRows_ReturnsNotFound()
        {
            var result = await Service().GetRoleRightsAsync(new RoleRightQueryDTO { RoleId = 9 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetRoleRightsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleRightsAsync(new RoleRightQueryDTO { RoleId = 2 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRoleRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleRightsAsync(new RoleRightQueryDTO { RoleId = 2 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_Done_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = Body(2, 1);

            var result = await Service().UpdateRoleRightsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedInput);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_OtherRoleLowersTheRoleRightsPage_IsAllowed()
        {
            var result = await Service().UpdateRoleRightsAsync(Body(2, 0));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public async Task UpdateRoleRightsAsync_OwnRoleLowersTheRoleRightsPage_ReturnsForbiddenWithoutSaving(int access)
        {
            var result = await Service().UpdateRoleRightsAsync(Body(TestUsers.SignedIn().RoleId, access));

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(EventMessages.RoleRightOwnAccess, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_OwnRoleKeepsReadWriteOnTheRoleRightsPage_IsSaved()
        {
            var result = await Service().UpdateRoleRightsAsync(Body(TestUsers.SignedIn().RoleId, 1));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_RoleNotFound_ReturnsNotFound()
        {
            _repository.Outcome = new EventSaveResult { Result = (int)RoleRightSaveStatus.RoleNotFound };

            var result = await Service().UpdateRoleRightsAsync(Body(2, 1));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(EventMessages.RoleRightRoleNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_PageNotFound_ReturnsUnprocessableEntity()
        {
            _repository.Outcome = new EventSaveResult { Result = (int)RoleRightSaveStatus.PageNotFound };

            var result = await Service().UpdateRoleRightsAsync(Body(2, 1));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(EventMessages.RoleRightPageNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new EventSaveResult { Result = 0 };

            var result = await Service().UpdateRoleRightsAsync(Body(2, 1));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateRoleRightsAsync(Body(2, 1));

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateRoleRightsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateRoleRightsAsync(Body(2, 1));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
