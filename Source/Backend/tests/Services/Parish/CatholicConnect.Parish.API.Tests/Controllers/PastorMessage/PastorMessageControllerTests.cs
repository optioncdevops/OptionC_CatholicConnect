namespace CatholicConnect.Parish.API.Tests.Controllers.PastorMessage
{
    /// <summary>
    /// Tests for <see cref="PastorMessageController"/>: the class is protected by the token and the Pastor Message feature (91), no action overrides it or is
    /// anonymous, the read is a GET without a value and the save a POST with a JSON body, the message carries no parish or audit value, each action calls its
    /// service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class PastorMessageControllerTests
    {
        private static readonly string[] _actions = [nameof(PastorMessageController.GetPastorMessage), nameof(PastorMessageController.SavePastorMessage)];

        private readonly FakePastorMessageService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PastorMessageController Create()
        {
            return new PastorMessageController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Pastor Message feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePastorMessageFeature()
        {
            var controller = typeof(PastorMessageController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PastorMessage, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(91, (int)ParishFeature.PastorMessage);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(PastorMessageController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(PastorMessageController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(PastorMessageController), action)).Name);
        }

        /// <summary>The controller declares exactly the two actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheTwoActions()
        {
            string[] actions = [.. typeof(PastorMessageController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>The read is a GET and the save a POST.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PastorMessageController), nameof(PastorMessageController.GetPastorMessage)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PastorMessageController), nameof(PastorMessageController.SavePastorMessage)));
        }

        /// <summary>The read takes no value (the message is the token's parish) and the save reads a JSON body.</summary>
        [Fact]
        public void Bindings_AreTheTokensParishAndAJsonBody()
        {
            Assert.Empty(typeof(PastorMessageController).GetMethod(nameof(PastorMessageController.GetPastorMessage))!.GetParameters());
            Assert.NotNull(typeof(PastorMessageController).GetMethod(nameof(PastorMessageController.SavePastorMessage))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The message carries only the text: no parish, user or audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            var properties = typeof(PastorMessageDTO).GetProperties();

            Assert.Equal(nameof(PastorMessageDTO.Message), Assert.Single(properties).Name);
            Assert.DoesNotContain(properties, property => property.Name is "ParishId" or "UserId" or "RoleId" or "CreatedBy" or "UpdatedBy");
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = new PastorMessageDTO { Message = "Peace be with you." };

            await controller.GetPastorMessage();
            Assert.Null(_service.LastArgument);
            await controller.SavePastorMessage(form);
            Assert.Same(form, _service.LastArgument);

            Assert.Equal([nameof(IPastorMessageService.GetMessageAsync), nameof(IPastorMessageService.SaveMessageAsync)], _service.Calls);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetPastorMessage(), await controller.SavePastorMessage(new PastorMessageDTO())];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
