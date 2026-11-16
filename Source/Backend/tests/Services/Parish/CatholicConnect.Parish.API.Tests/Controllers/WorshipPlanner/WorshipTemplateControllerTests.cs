namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipTemplateController"/>: the class is protected by the token and the Worship Templates feature (93), no action overrides it or is
    /// anonymous, the list is a GET and the remove a DELETE, both read the query string, no request carries a parish or an audit value, each action calls its
    /// service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class WorshipTemplateControllerTests
    {
        private static readonly string[] _actions = [nameof(WorshipTemplateController.GetWorshipTemplates), nameof(WorshipTemplateController.RemoveWorshipTemplate)];

        private readonly FakeWorshipTemplateService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private WorshipTemplateController Create()
        {
            return new WorshipTemplateController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Worship Templates feature, not the Worship Services one.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheWorshipTemplatesFeature()
        {
            var controller = typeof(WorshipTemplateController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.WorshipTemplates, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(93, (int)ParishFeature.WorshipTemplates);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(WorshipTemplateController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(WorshipTemplateController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(WorshipTemplateController), action)).Name);
        }

        /// <summary>Each action reads its value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(WorshipTemplateController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The controller declares exactly the two actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheTwoActions()
        {
            string[] actions = [.. typeof(WorshipTemplateController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>The list is a GET and the remove a DELETE.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipTemplateController), nameof(WorshipTemplateController.GetWorshipTemplates)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(WorshipTemplateController), nameof(WorshipTemplateController.RemoveWorshipTemplate)));
        }

        /// <summary>The query carries no parish or audit value, and no action takes a parish or a user.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            string[] names = [.. typeof(WorshipTemplateQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(WorshipTemplateController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new WorshipTemplateQueryDTO { Search = "Sun" };

            await controller.GetWorshipTemplates(query);
            Assert.Same(query, _service.LastArgument);
            await controller.RemoveWorshipTemplate(6);
            Assert.Equal(6, _service.LastArgument);

            Assert.Equal([nameof(IWorshipTemplateService.GetTemplatesAsync), nameof(IWorshipTemplateService.RemoveTemplateAsync)], _service.Calls);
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
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetWorshipTemplates(new WorshipTemplateQueryDTO()), await controller.RemoveWorshipTemplate(6)];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
