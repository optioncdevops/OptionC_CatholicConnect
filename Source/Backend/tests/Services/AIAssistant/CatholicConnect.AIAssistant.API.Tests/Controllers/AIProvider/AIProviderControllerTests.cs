namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIProvider
{
    /// <summary>
    /// Tests for <see cref="AIProviderController"/>: the class needs the token and the AI Providers staff right (feature 23), each action has its verb and its name, calls its service method with the
    /// bound argument and maps the status of the ResultArgs to the HTTP answer; nothing is deleted (no DELETE action).
    /// </summary>
    public class AIProviderControllerTests
    {
        private readonly FakeAIProviderService _service = new();

        private AIProviderController Controller()
        {
            return new AIProviderController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Providers and Models page (menu feature 23).
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheProvidersRight()
        {
            Assert.NotNull(typeof(AIProviderController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Providers, typeof(AIProviderController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(23, (int)AIAssistantFeature.Providers);
        }

        /// <summary>
        /// Each action has the verb and the action name of the contract; the controller has no other public action and no DELETE.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbsAndNames()
        {
            var controller = typeof(AIProviderController);
            (string Name, Type Verb)[] expected =
            [
                (nameof(AIProviderController.GetAIProviderCatalogList), typeof(HttpGetAttribute)),
                (nameof(AIProviderController.GetAIModelList), typeof(HttpGetAttribute)),
                (nameof(AIProviderController.GetAITokenWeightList), typeof(HttpGetAttribute)),
                (nameof(AIProviderController.AddAIProvider), typeof(HttpPostAttribute)),
                (nameof(AIProviderController.SaveAIModel), typeof(HttpPostAttribute)),
                (nameof(AIProviderController.UpdateAIProvider), typeof(HttpPutAttribute)),
                (nameof(AIProviderController.UpdateAIModel), typeof(HttpPutAttribute)),
                (nameof(AIProviderController.UpdateAITokenWeight), typeof(HttpPutAttribute))
            ];

            foreach (var (name, verb) in expected)
            {
                var method = controller.GetMethod(name)!;
                Assert.Single(method.GetCustomAttributes(verb));
                Assert.Equal(name, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            }

            Assert.Equal(expected.Length, controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
            Assert.DoesNotContain(controller.GetMethods(), method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null);
        }

        /// <summary>
        /// The update inputs never take an audit column from the request.
        /// </summary>
        [Fact]
        public void Inputs_DoNotAcceptAnAuditValueFromTheRequest()
        {
            Type[] inputs = [typeof(AIProviderUpdateDTO), typeof(AIModelDTO), typeof(AIModelUpdateDTO), typeof(AITokenWeightDTO)];

            Assert.All(inputs, input => Assert.DoesNotContain(input.GetProperties(), property => property.Name.EndsWith("By", StringComparison.Ordinal) || property.Name.Equals("Currency", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodWithTheArgument()
        {
            var controller = Controller();
            var modelQuery = new AIModelQueryDTO { ProviderId = 1 };
            var model = new AIModelDTO { ProviderId = 1, ModelCode = "model-x" };
            var provider = new AIProviderUpdateDTO { Id = 1 };
            var modelUpdate = new AIModelUpdateDTO { Id = 4 };
            var weight = new AITokenWeightDTO { ModelId = 4 };

            await controller.GetAIProviderCatalogList();
            await controller.GetAIModelList(modelQuery);
            Assert.Same(modelQuery, _service.LastArgument);
            await controller.GetAITokenWeightList();
            await controller.SaveAIModel(model);
            Assert.Same(model, _service.LastArgument);
            await controller.UpdateAIProvider(provider);
            Assert.Same(provider, _service.LastArgument);
            await controller.UpdateAIModel(modelUpdate);
            Assert.Same(modelUpdate, _service.LastArgument);
            await controller.UpdateAITokenWeight(weight);
            Assert.Same(weight, _service.LastArgument);

            Assert.Equal(7, _service.Calls.Count);
            Assert.Equal(nameof(IAIProviderService.GetAIProviderCatalogListAsync), _service.Calls[0]);
            Assert.Equal(nameof(IAIProviderService.UpdateAITokenWeightAsync), _service.Calls[^1]);
        }

        /// <summary>
        /// The reads answer 200, a created row answers 201, and the refusals map to their HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Posts_MapTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };

            var model = await Controller().SaveAIModel(new AIModelDTO());

            Assert.Equal(expected, ActionResults.StatusOf(model));
        }

        /// <summary>
        /// An update answers 200 when the service succeeds and the refusals map to their HTTP status.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Puts_MapTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };

            var provider = await Controller().UpdateAIProvider(new AIProviderUpdateDTO());
            var model = await Controller().UpdateAIModel(new AIModelUpdateDTO());
            var weight = await Controller().UpdateAITokenWeight(new AITokenWeightDTO());

            Assert.Equal(expected, ActionResults.StatusOf(provider));
            Assert.Equal(expected, ActionResults.StatusOf(model));
            Assert.Equal(expected, ActionResults.StatusOf(weight));
        }
        /// <summary>
        /// A provider add is a POST named AddAIProvider on the AI Providers right; it passes the input on and maps the status (201, 400, 409).
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task AddAIProvider_ServiceAnswers_MapsTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var input = new AIProviderAddDTO { Name = "xAI Grok", Code = "xai", BaseUrl = "https://api.x.ai/v1" };

            var result = await Controller().AddAIProvider(input);

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIProviderController), nameof(AIProviderController.AddAIProvider)));
            Assert.Equal("AddAIProvider", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIProviderController), nameof(AIProviderController.AddAIProvider))[0].Name);
            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIProviderService.AddAIProviderAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// The provider add input has no kind (only the OpenAI compatible kind can be added) and no audit column.
        /// </summary>
        [Fact]
        public void AddInput_HasNoKindAndNoAuditColumn()
        {
            Assert.Equal(["BaseUrl", "Code", "Name"], typeof(AIProviderAddDTO).GetProperties().Select(property => property.Name).Order().ToList());
        }
    }
}
