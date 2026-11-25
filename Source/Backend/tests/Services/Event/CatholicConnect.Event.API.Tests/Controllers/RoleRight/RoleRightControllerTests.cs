namespace CatholicConnect.Event.API.Tests.Controllers.RoleRight
{
    /// <summary>
    /// Tests for <see cref="RoleRightController"/>: the class needs a token and the Role Rights right, each action has its verb, calls its service
    /// method once with the bound arguments and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class RoleRightControllerTests
    {
        private readonly FakeRoleRightService _service = new();

        private RoleRightController Controller()
        {
            return new RoleRightController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheRoleRightsRight()
        {
            Assert.NotNull(typeof(RoleRightController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(RoleRightController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.RoleRights, typeof(RoleRightController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleRightController), nameof(RoleRightController.GetRoleRightRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleRightController), nameof(RoleRightController.GetRoleRights)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RoleRightController), nameof(RoleRightController.UpdateRoleRights)));
        }

        [Fact]
        public async Task GetRoleRightRoles_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetRoleRightRoles();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleRightService.GetRoleRightRolesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetRoleRights_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new RoleRightQueryDTO { RoleId = 2 };

            var result = await Controller().GetRoleRights(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleRightService.GetRoleRightsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRoleRights_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRoleRights(new RoleRightQueryDTO { RoleId = 9 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateRoleRights_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new RoleRightDTO { RoleId = 2, Rights = [new RoleRightItemDTO { FeatureId = 3, AccessRight = 2 }] };

            var result = await Controller().UpdateRoleRights(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleRightService.UpdateRoleRightsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateRoleRights_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = EventMessages.RoleRightOwnAccess };

            var result = await Controller().UpdateRoleRights(new RoleRightDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
