namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipRoleController"/>: the class is protected by the token and the Teams and Roles feature (60), no action overrides it or is
    /// anonymous, each action carries its verb and its action name, the save reads a JSON body and the delete the query string, the role carries no parish or
    /// audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer (the save answers
    /// 201 for an add and 200 for a rename).
    /// </summary>
    public class WorshipRoleControllerTests
    {
        private static readonly string[] _actions =
            [nameof(WorshipRoleController.GetWorshipRoles), nameof(WorshipRoleController.SaveWorshipRole), nameof(WorshipRoleController.DeleteWorshipRole)];

        private readonly FakeWorshipRoleService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private WorshipRoleController Create()
        {
            return new WorshipRoleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Teams and Roles feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheTeamsAndRolesFeature()
        {
            var controller = typeof(WorshipRoleController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.TeamsAndRoles, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(60, (int)ParishFeature.TeamsAndRoles);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(WorshipRoleController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(WorshipRoleController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(WorshipRoleController), action)).Name);
        }

        /// <summary>The controller declares exactly the three actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheThreeActions()
        {
            string[] actions = [.. typeof(WorshipRoleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipRoleController), nameof(WorshipRoleController.GetWorshipRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(WorshipRoleController), nameof(WorshipRoleController.SaveWorshipRole)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(WorshipRoleController), nameof(WorshipRoleController.DeleteWorshipRole)));
        }

        /// <summary>The list takes no value, the save reads a JSON body and the delete the query string.</summary>
        [Fact]
        public void Bindings_AreTheTokensParishABodyAndTheQueryString()
        {
            Assert.Empty(typeof(WorshipRoleController).GetMethod(nameof(WorshipRoleController.GetWorshipRoles))!.GetParameters());
            Assert.NotNull(typeof(WorshipRoleController).GetMethod(nameof(WorshipRoleController.SaveWorshipRole))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(WorshipRoleController).GetMethod(nameof(WorshipRoleController.DeleteWorshipRole))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The role carries only its identifier and name.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            string[] names = [.. typeof(WorshipRoleDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal([nameof(WorshipRoleDTO.Id), nameof(WorshipRoleDTO.Name)], names.Order());
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var role = new WorshipRoleDTO { Name = "Cantor" };

            await controller.GetWorshipRoles();
            Assert.Null(_service.LastArgument);
            await controller.SaveWorshipRole(role);
            Assert.Same(role, _service.LastArgument);
            await controller.DeleteWorshipRole(2);
            Assert.Equal(2, _service.LastArgument);

            Assert.Equal([nameof(IWorshipRoleService.GetRolesAsync), nameof(IWorshipRoleService.SaveRoleAsync), nameof(IWorshipRoleService.DeleteRoleAsync)], _service.Calls);
        }

        /// <summary>A new role answers 201 and a rename 200, each with the envelope.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        public async Task SaveWorshipRole_AddedOrRenamed_ReturnsItsStatusWithTheEnvelope(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().SaveWorshipRole(new WorshipRoleDTO { Id = code == ErrorCodes.Created ? 0 : 2, Name = "Cantor" });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetWorshipRoles(), await controller.SaveWorshipRole(new WorshipRoleDTO { Name = "Cantor" }), await controller.DeleteWorshipRole(2)];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
