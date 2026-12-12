namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AICustomerKey
{
    /// <summary>
    /// Tests for the two staff actions the AI Keys page added to <see cref="AICustomerKeyController"/>: the key list (HTTP GET) and enabling or disabling a key (HTTP PUT); the same Keys right applies
    /// and a key is never part of a response.
    /// </summary>
    public class AIKeyAdminControllerTests
    {
        private readonly FakeAICustomerKeyService _service = new();
        private readonly FakeAIKeyTestService _testService = new();

        private AICustomerKeyController Controller()
        {
            return new AICustomerKeyController(_service, _testService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The list is a GET and the status change is a PUT, each with its action name constant.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbsAndNames()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.GetAIKeyList)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.UpdateAIKeyStatus)));
            Assert.Equal("GetAIKeyList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.GetAIKeyList))[0].Name);
            Assert.Equal("UpdateAIKeyStatus", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.UpdateAIKeyStatus))[0].Name);
        }

        /// <summary>
        /// The status input names the key and the status only: the updater is the signed-in user, never a value of the request.
        /// </summary>
        [Fact]
        public void StatusInput_DoesNotAcceptAnAuditValueFromTheRequest()
        {
            string[] names = [.. typeof(AIKeyStatusDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["Id", "Status"], names.Order());
        }

        /// <summary>
        /// The list calls the service once with the bound query and answers 200.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIKeyList_ServiceSucceeds_ReturnsOk()
        {
            var query = new AIKeyQueryDTO { Status = 1 };

            var result = await Controller().GetAIKeyList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.GetAIKeyListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>
        /// The status change calls the service once with the bound input and maps the answer.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateAIKeyStatus_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var input = new AIKeyStatusDTO { Id = 9, Status = 3 };

            var result = await Controller().UpdateAIKeyStatus(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.UpdateAIKeyStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
