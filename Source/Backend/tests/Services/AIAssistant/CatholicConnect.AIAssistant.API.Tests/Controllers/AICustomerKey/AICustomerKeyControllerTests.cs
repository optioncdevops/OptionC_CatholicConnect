namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AICustomerKey
{
    /// <summary>
    /// Tests for <see cref="AICustomerKeyController"/>: the class needs the token and the AI Keys staff right (feature 22), each action has its verb and its name, calls its service method
    /// once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and the key is never part of a response.
    /// </summary>
    public class AICustomerKeyControllerTests
    {
        private const string PlainKey = "sk-ant-api03-SECRET-abcd1234wxyz";

        private readonly FakeAICustomerKeyService _service = new();
        private readonly FakeAIKeyTestService _testService = new();

        private AICustomerKeyController Controller()
        {
            return new AICustomerKeyController(_service, _testService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Keys page (menu feature 22, its own right), not the AI Customers right.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheKeysRight()
        {
            Assert.NotNull(typeof(AICustomerKeyController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Keys, typeof(AICustomerKeyController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(22, (int)AIAssistantFeature.Keys);
        }

        /// <summary>
        /// Each action answers to its HTTP verb and carries its action name constant.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbsAndNames()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.GetAIProviderList)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.GetAIPlatformKeyList)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.SaveAICustomerKey)));
            Assert.Equal("GetAIProviderList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.GetAIProviderList))[0].Name);
            Assert.Equal("GetAIPlatformKeyList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.GetAIPlatformKeyList))[0].Name);
            Assert.Equal("SaveAICustomerKey", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.SaveAICustomerKey))[0].Name);
        }

        /// <summary>
        /// The input names the account, provider, label and key only: no audit column and no cipher text come from the request.
        /// </summary>
        [Fact]
        public void Input_DoesNotAcceptAnAuditValueOrACipherFromTheRequest()
        {
            string[] names = [.. typeof(AICustomerApiKeyDTO).GetProperties().Select(property => property.Name)];

            string[] expected = ["AccountId", "ApiKey", "Label", "LimitPeriod", "ModelIds", "NewModelCodes", "ProviderId", "TokenLimit"];
            Assert.Equal(expected, names.Order());
        }

        /// <summary>
        /// The provider list answers 200 and calls the service once.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIProviderList_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetAIProviderList();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.GetAIProviderListAsync)], _service.Calls);
        }

        /// <summary>
        /// The platform key list answers 200 and calls the service once.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIPlatformKeyList_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetAIPlatformKeyList();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.GetAIPlatformKeyListAsync)], _service.Calls);
        }

        /// <summary>
        /// A request without a user answers 401 on a list.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIProviderList_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetAIProviderList();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A saved key answers 201 with the id, passes the input on, and the response does not contain the key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerKey_ServiceCreates_Returns201AndTheResponseHasNoKey()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 15 };
            var input = new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = PlainKey };

            var result = await Controller().SaveAICustomerKey(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.SaveAICustomerKeyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.DoesNotContain(PlainKey, System.Text.Json.JsonSerializer.Serialize(((ObjectResult)result).Value), StringComparison.Ordinal);
        }

        /// <summary>
        /// The refusals of the service map to their HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveAICustomerKey_ServiceRefuses_MapsTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var result = await Controller().SaveAICustomerKey(new AICustomerApiKeyDTO { AccountId = 5, ProviderId = 1, ApiKey = PlainKey });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }
        /// <summary>
        /// A platform key add is a POST named AddAIPlatformKey on the AI Keys right; a saved key answers 201, the input is passed on and the response does not contain the key.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIPlatformKey_ServiceCreates_Returns201AndTheResponseHasNoKey()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 21 };
            var input = new AIPlatformKeyDTO { ProviderId = 2, Label = "OptionC OpenAI", ApiKey = PlainKey };

            var result = await Controller().AddAIPlatformKey(input);

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.AddAIPlatformKey)));
            Assert.Equal("AddAIPlatformKey", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerKeyController), nameof(AICustomerKeyController.AddAIPlatformKey))[0].Name);
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerKeyService.AddAIPlatformKeyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.DoesNotContain(PlainKey, System.Text.Json.JsonSerializer.Serialize(((ObjectResult)result).Value), StringComparison.Ordinal);
        }

        /// <summary>
        /// The refusals of a platform key add map to their HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task AddAIPlatformKey_ServiceRefuses_MapsTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var result = await Controller().AddAIPlatformKey(new AIPlatformKeyDTO { ProviderId = 2, Label = "L", ApiKey = PlainKey });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// The platform key input has no audit column, no cipher text and no key reference: only the provider, the label and the key.
        /// </summary>
        [Fact]
        public void PlatformKeyInput_HasOnlyProviderLabelKeyLimitAndModels()
        {
            Assert.Equal(["ApiKey", "Label", "LimitPeriod", "ModelIds", "NewModelCodes", "ProviderId", "TokenLimit"], typeof(AIPlatformKeyDTO).GetProperties().Select(property => property.Name).Order().ToList());
        }
    }
}
