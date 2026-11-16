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
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(BishopMessageController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheTwoMessageActions()
        {
            string[] actions = [.. typeof(BishopMessageController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(BishopMessageController.GetMessage), nameof(BishopMessageController.SaveMessage)], actions.Order());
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
    }
}
