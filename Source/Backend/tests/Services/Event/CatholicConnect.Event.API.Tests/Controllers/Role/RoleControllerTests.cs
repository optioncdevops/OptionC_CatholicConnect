namespace CatholicConnect.Event.API.Tests.Controllers.Role
{
    /// <summary>
    /// Tests for <see cref="RoleController"/>: the class needs a token and the Roles right (the pick list needs the Users right), each action has its verb, calls its service method
    /// once with the bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the organisation or an audit field.
    /// </summary>
    public class RoleControllerTests
    {
        private readonly FakeRoleService _service = new();

        private RoleController Controller()
        {
            return new RoleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheRolesRight()
        {
            Assert.NotNull(typeof(RoleController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(RoleController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Roles, typeof(RoleController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(44, (int)EventFeature.Roles);
        }

        [Fact]
        public void GetRoleOptions_NeedsTheUsersRight_BecauseTheUserFormShowsIt()
        {
            var attribute = typeof(RoleController).GetMethod(nameof(RoleController.GetRoleOptions))!.GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(EventFeature.Users, attribute.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleController), nameof(RoleController.GetRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleController), nameof(RoleController.GetRoleById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleController), nameof(RoleController.GetRoleOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(RoleController), nameof(RoleController.SaveRole)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RoleController), nameof(RoleController.UpdateRole)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(RoleController), nameof(RoleController.DeleteRole)));
        }

        [Fact]
        public void Dtos_CarryNoOrganizationAndNoAuditField()
        {
            foreach (var type in new[] { typeof(RoleDTO), typeof(RoleQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("OrgId", names);
                Assert.DoesNotContain("IsBuiltIn", names);
                Assert.DoesNotContain("IsDeleted", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetRoles_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new RoleQueryDTO { Search = "co" };

            var result = await Controller().GetRoles(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.GetRoleListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRoleById_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetRoleById(1001);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.GetRoleByIdAsync)], _service.Calls);
            Assert.Equal(1001, _service.LastId);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        public async Task GetRoleById_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRoleById(1001);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetRoleOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetRoleOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.GetRoleOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveRole_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 1001 };
            var input = new RoleDTO { RoleName = "Coordinator" };

            var result = await Controller().SaveRole(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.AddRoleAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveRole_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.RoleNameExists };

            var result = await Controller().SaveRole(new RoleDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateRole_ServiceSucceeds_ReturnsOkAndPassesTheIdAndBody()
        {
            var input = new RoleDTO { RoleName = "Coordinator" };

            var result = await Controller().UpdateRole(1001, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.UpdateRoleAsync)], _service.Calls);
            Assert.Equal(1001, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateRole_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = EventMessages.RoleBuiltIn };

            var result = await Controller().UpdateRole(2, new RoleDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteRole_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteRole(1001);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.DeleteRoleAsync)], _service.Calls);
            Assert.Equal(1001, _service.LastId);
        }

        [Fact]
        public async Task DeleteRole_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.RoleInUse };

            var result = await Controller().DeleteRole(1001);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
