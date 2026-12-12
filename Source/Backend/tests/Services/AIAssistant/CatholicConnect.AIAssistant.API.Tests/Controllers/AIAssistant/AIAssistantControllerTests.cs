namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIAssistant
{
    /// <summary>
    /// Tests for the portal side of <see cref="AIAssistantController"/>: it needs a valid token but deliberately no staff right, the status action delegates once to the service and the
    /// diocese, parish and user are never an input of the request.
    /// </summary>
    public class AIAssistantControllerTests
    {
        private readonly FakeAIAssistantService _service = new();

        private AIAssistantController Controller()
        {
            return new AIAssistantController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and has no staff attribute, so a Diocese or Parish portal token passes the filter and is scoped by its own claims.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndHasNoStaffRight()
        {
            Assert.NotNull(typeof(AIAssistantController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(AIAssistantController).GetCustomAttribute<StaffAccessAttribute>());
            Assert.Empty(typeof(AIAssistantController).GetMethod(nameof(AIAssistantController.GetAIAssistantStatus))!.GetCustomAttributes<StaffAccessAttribute>());
        }

        /// <summary>
        /// The status action is a GET named GetAIAssistantStatus and takes no parameter, so no id, diocese or user can come from the request.
        /// </summary>
        [Fact]
        public void GetAIAssistantStatus_IsAGetWithNoParameters()
        {
            var method = typeof(AIAssistantController).GetMethod(nameof(AIAssistantController.GetAIAssistantStatus))!;

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIAssistantController), nameof(AIAssistantController.GetAIAssistantStatus)));
            Assert.Equal("GetAIAssistantStatus", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIAssistantController), nameof(AIAssistantController.GetAIAssistantStatus))[0].Name);
            Assert.Empty(method.GetParameters());
        }

        /// <summary>
        /// The status answers 200 and calls the service once.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAssistantStatus_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetAIAssistantStatus();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIAssistantService.GetAIAssistantStatusAsync)], _service.Calls);
        }

        /// <summary>
        /// The refusals of the service map to their HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetAIAssistantStatus_ServiceRefuses_MapsTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var result = await Controller().GetAIAssistantStatus();

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }
    }
}
