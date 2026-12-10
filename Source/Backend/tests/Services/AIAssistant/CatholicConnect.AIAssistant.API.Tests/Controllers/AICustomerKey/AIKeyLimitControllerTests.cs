namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AICustomerKey
{
    /// <summary>
    /// Tests for the key edit action (<see cref="AICustomerKeyController.UpdateAIKey"/>): a PUT with its action name constant, the bound input reaches the service, the HTTP status follows the service
    /// answer, and the inputs have no audit value.
    /// </summary>
    public class AIKeyLimitControllerTests
    {
        private readonly FakeAICustomerKeyService _service = new();
        private readonly FakeAIKeyTestService _testService = new();

        private AICustomerKeyController Controller()
        {
            return new AICustomerKeyController(_service, _testService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The edit is a PUT named by the ApiActionName constant.
        /// </summary>
        [Fact]
        public void UpdateAIKey_IsAPutWithItsActionName()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.UpdateAIKey)));
            Assert.Equal(ApiActionName.AIAssistant.UpdateAIKey, ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.UpdateAIKey))[0].Name);
        }

        /// <summary>
        /// The edit input and the key inputs name no audit column: the updater is the signed-in user.
        /// </summary>
        [Fact]
        public void Inputs_DoNotAcceptAnAuditValueFromTheRequest()
        {
            Type[] inputs = [typeof(AIKeyUpdateDTO), typeof(AICustomerApiKeyDTO), typeof(AIPlatformKeyDTO)];

            Assert.All(inputs, input => Assert.DoesNotContain(input.GetProperties(), property => property.Name.EndsWith("By", StringComparison.Ordinal)));
        }

        /// <summary>
        /// The edit calls the service once with the bound input and maps the answer to the HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateAIKey_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var input = new AIKeyUpdateDTO { Id = 9, TokenLimit = 100, LimitPeriod = 1 };

            var result = await Controller().UpdateAIKey(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.UpdateAIKeyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
