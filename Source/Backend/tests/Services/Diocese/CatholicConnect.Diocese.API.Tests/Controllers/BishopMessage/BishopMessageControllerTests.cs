namespace CatholicConnect.Diocese.API.Tests.Controllers.BishopMessage
{
    /// <summary>
    /// Tests for <see cref="BishopMessageController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class BishopMessageControllerTests
    {
        private readonly FakeBishopMessageService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheBishopMessageFeature()
        {
            Assert.NotNull(typeof(BishopMessageController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.BishopMessage, typeof(BishopMessageController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(6, (int)DioceseFeature.BishopMessage);
        }

        [Theory]
        [InlineData(nameof(BishopMessageController.GetMessage), typeof(HttpGetAttribute))]
        [InlineData(nameof(BishopMessageController.SaveMessage), typeof(HttpPutAttribute))]
        [InlineData(nameof(BishopMessageController.GetMessageHistory), typeof(HttpGetAttribute))]
        [InlineData(nameof(BishopMessageController.GetMessageVersion), typeof(HttpGetAttribute))]
        [InlineData(nameof(BishopMessageController.RestoreMessageVersion), typeof(HttpPutAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(BishopMessageController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheMessageAndHistoryActions()
        {
            string[] actions = [.. typeof(BishopMessageController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(BishopMessageController.GetMessage), nameof(BishopMessageController.GetMessageHistory), nameof(BishopMessageController.GetMessageVersion), nameof(BishopMessageController.RestoreMessageVersion), nameof(BishopMessageController.SaveMessage)], actions.Order());
        }

        [Fact]
        public async Task GetMessage_ServiceSucceeds_ReturnsOk()
        {
            var result = await new BishopMessageController(_service).GetMessage();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBishopMessageService.GetMessageAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveMessage_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new BishopMessageDTO { Message = "Peace." };

            var result = await new BishopMessageController(_service).SaveMessage(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBishopMessageService.SaveMessageAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveMessage_ServiceAnswersInternalServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new BishopMessageController(_service).SaveMessage(new BishopMessageDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        /// <summary>The history action passes the query to the service and answers 200.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistory_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new BishopMessageHistoryQueryDTO();

            var result = await new BishopMessageController(_service).GetMessageHistory(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBishopMessageService.GetMessageHistoryAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>The version action passes the query to the service and answers 200.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageVersion_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new BishopMessageVersionQueryDTO { VersionNo = 2 };

            var result = await new BishopMessageController(_service).GetMessageVersion(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBishopMessageService.GetMessageVersionAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>The restore action passes the body to the service and answers 200.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersion_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new BishopMessageRestoreDTO { VersionNo = 2, ExpectedVersionNo = 4 };

            var result = await new BishopMessageController(_service).RestoreMessageVersion(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBishopMessageService.RestoreMessageVersionAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>A conflict from the service is answered as 409.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersion_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.BishopMessageConflict };

            var result = await new BishopMessageController(_service).RestoreMessageVersion(new BishopMessageRestoreDTO { VersionNo = 1 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
