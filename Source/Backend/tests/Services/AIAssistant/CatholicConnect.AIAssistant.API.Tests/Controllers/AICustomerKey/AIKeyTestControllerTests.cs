namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AICustomerKey
{
    /// <summary>
    /// Tests for the staff connection test (TestAIKey) and the staff test message (SendAICustomerTestMessage) added to the keys and customers controllers: both are POST actions under the staff right of
    /// their page (a write right), call the test service once with the bound input and map the status of its answer.
    /// </summary>
    public class AIKeyTestControllerTests
    {
        private readonly FakeAICustomerKeyService _keyService = new();
        private readonly FakeAICustomerService _customerService = new();
        private readonly FakeAIKeyTestService _testService = new();

        /// <summary>
        /// Both actions are POST (so the staff filter asks for Read/Write) with their action name constants, on controllers bound to the Keys and Customers features.
        /// </summary>
        [Fact]
        public void Actions_ArePostWithTheirNamesUnderTheStaffRights()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.TestAIKey)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerController), nameof(AICustomerController.SendAICustomerTestMessage)));
            Assert.Equal("TestAIKey", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.TestAIKey))[0].Name);
            Assert.Equal("SendAICustomerTestMessage", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerController), nameof(AICustomerController.SendAICustomerTestMessage))[0].Name);
            Assert.Equal(AIAssistantFeature.Keys, typeof(AICustomerKeyController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(AIAssistantFeature.Customers, typeof(AICustomerController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
        }

        /// <summary>
        /// The key test calls the test service once with the bound input and maps the answer.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(AIAssistantErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        public async Task TestAIKey_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _testService.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var controller = new AICustomerKeyController(_keyService, _testService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var input = new AIKeyTestDTO { Id = 7 };

            var result = await controller.TestAIKey(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIKeyTestService.TestAIKeyAsync)], _testService.Calls);
            Assert.Same(input, _testService.LastArgument);
            Assert.Empty(_keyService.Calls);
        }

        /// <summary>
        /// The test message calls the test service once with the bound input and maps the answer.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(AIAssistantErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        public async Task SendAICustomerTestMessage_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _testService.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var controller = new AICustomerController(_customerService, _testService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var input = new AICustomerTestMessageDTO { AccountId = 3, Message = "hello" };

            var result = await controller.SendAICustomerTestMessage(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIKeyTestService.SendAICustomerTestMessageAsync)], _testService.Calls);
            Assert.Same(input, _testService.LastArgument);
        }
    }
}
