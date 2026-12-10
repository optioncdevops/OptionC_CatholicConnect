namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AISetting
{
    /// <summary>
    /// Tests for <see cref="AISettingController"/>: the class needs the token and the AI Settings staff right (feature 27), every action has the expected verb, action name and Swagger text, each action calls its
    /// service method once with the bound argument and answers from the service status, and no input carries a user or an audit column.
    /// </summary>
    public class AISettingControllerTests
    {
        private readonly FakeAISettingService _service = new();

        private AISettingController Controller()
        {
            return new AISettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the staff right on the AI Settings page (feature 27), and is in the AIAssistant Swagger group.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheSettingsRight()
        {
            Assert.NotNull(typeof(AISettingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(AIAssistantFeature.Settings, typeof(AISettingController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(27, (int)AIAssistantFeature.Settings);
            Assert.Equal(Constant.SwaggerModuleDoc.AIAssistant, typeof(AISettingController).GetCustomAttribute<ApiExplorerSettingsAttribute>()!.GroupName);
        }

        /// <summary>
        /// Each action has its HTTP verb, its action name constant and its Swagger text; the controller has exactly these four public actions.
        /// </summary>
        /// <param name="action">The method name.</param>
        /// <param name="verb">The attribute type of the verb.</param>
        [Theory]
        [InlineData(nameof(AISettingController.GetAISettingList), typeof(HttpGetAttribute))]
        [InlineData(nameof(AISettingController.UpdateAISettings), typeof(HttpPutAttribute))]
        [InlineData(nameof(AISettingController.ResetAISetting), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(AISettingController.ResetAISettingList), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerbItsNameAndItsSwaggerText(string action, Type verb)
        {
            var method = typeof(AISettingController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;

            Assert.Single(method.GetCustomAttributes(verb));
            Assert.Equal(action, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
            var swagger = method.GetCustomAttribute<Swashbuckle.AspNetCore.Annotations.SwaggerOperationAttribute>()!;
            Assert.False(string.IsNullOrWhiteSpace(swagger.Summary));
            Assert.False(string.IsNullOrWhiteSpace(swagger.Description));
            Assert.Equal(4, typeof(AISettingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length);
        }

        /// <summary>
        /// The four action names are the constants of ApiActionName.AIAssistant, with the text of the method name.
        /// </summary>
        [Fact]
        public void ActionNames_AreTheApiActionNameConstants()
        {
            Assert.Equal("GetAISettingList", ApiActionName.AIAssistant.GetAISettingList);
            Assert.Equal("UpdateAISettings", ApiActionName.AIAssistant.UpdateAISettings);
            Assert.Equal("ResetAISetting", ApiActionName.AIAssistant.ResetAISetting);
            Assert.Equal("ResetAISettingList", ApiActionName.AIAssistant.ResetAISettingList);
        }

        /// <summary>
        /// Every action calls its service method once with the bound argument and answers from the service status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Actions_CallTheirServiceMethodAndReturnTheStatus()
        {
            var update = new AISettingUpdateDTO();
            var code = new AISettingCodeDTO();

            var read = await Controller().GetAISettingList();
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.SavedSuccessfully };
            var saved = await Controller().UpdateAISettings(update);
            Assert.Same(update, _service.LastArgument);
            var reset = await Controller().ResetAISetting(code);
            Assert.Same(code, _service.LastArgument);
            var resetAll = await Controller().ResetAISettingList();

            IActionResult[] results = [read, saved, reset, resetAll];
            Assert.All(results, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IAISettingService.GetAISettingListAsync), nameof(IAISettingService.UpdateAISettingListAsync), nameof(IAISettingService.ResetAISettingAsync), nameof(IAISettingService.ResetAISettingListAsync)], _service.Calls);
        }

        /// <summary>
        /// A 400 from the service (a value that is not valid) reaches the client as 400 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Update_WhenTheServiceRefuses_AnswersTheServiceStatus()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = AISettingMessages.UnknownCode };

            var result = await Controller().UpdateAISettings(new AISettingUpdateDTO());

            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(result));
            Assert.Equal("This setting is not known.", ((ResultArgs)((ObjectResult)result).Value!).StatusMessage);
        }

        /// <summary>
        /// No input carries a user or an audit column: the staff user comes only from the token.
        /// </summary>
        [Fact]
        public void Inputs_HaveNoUserOrAuditColumn()
        {
            string[] names = [.. new[] { typeof(AISettingCodeDTO), typeof(AISettingValueDTO), typeof(AISettingUpdateDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.Equal(["Code", "Code", "Settings", "Value"], names.Order());
        }
    }
}
