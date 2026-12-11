namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIChatController"/>: it is a portal controller (a token, no staff right), every action has its verb and action name, calls the service once with the bound input and
    /// maps the status of the service answer to the HTTP answer.
    /// </summary>
    public class AIChatControllerTests
    {
        private readonly FakeAIChatService _service = new();
        private readonly FakeAIActionService _actions = new();

        private AIChatController Controller()
        {
            return new AIChatController(_service, _actions) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a token and deliberately no staff right.
        /// </summary>
        [Fact]
        public void Controller_IsAuthorizeOnlyAndHasNoStaffRight()
        {
            Assert.NotNull(typeof(AIChatController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(AIChatController).GetCustomAttribute<StaffAccessAttribute>());
        }

        /// <summary>
        /// Every action has the expected verb and its action name constant.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbsAndNames()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatConversationList)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatConversationById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatModelList)));
            Assert.Equal("GetAIChatModelList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatModelList))[0].Name);
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIChatController), nameof(AIChatController.StartAIChatConversation)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIChatController), nameof(AIChatController.SendAIChatMessage)));
            Assert.Equal("SendAIChatMessage", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.SendAIChatMessage))[0].Name);
            Assert.Equal("StartAIChatConversation", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.StartAIChatConversation))[0].Name);
            Assert.Equal("GetAIChatConversationList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatConversationList))[0].Name);
            Assert.Equal("GetAIChatConversationById", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatConversationById))[0].Name);
        }

        /// <summary>
        /// The send action calls the service once with the bound message and maps the answer.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(AIAssistantErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SendAIChatMessage_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var input = new AIChatMessageDTO { Message = "hello", RoutePath = "/families" };

            var result = await Controller().SendAIChatMessage(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIChatService.SendAIChatMessageAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// The start action calls the service once and answers 201 when the service says Created.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAIChatConversation_ServiceCreated_ReturnsCreated()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };

            var result = await Controller().StartAIChatConversation(null);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIChatService.StartAIChatConversationAsync)], _service.Calls);
        }

        /// <summary>
        /// The two reads call the service once with the bound input and answer 200.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ServiceSucceeds_ReturnOk()
        {
            var query = new AIChatConversationQueryDTO();
            var key = new AIChatConversationKeyDTO { Id = 5 };

            var list = await Controller().GetAIChatConversationList(query);
            Assert.Same(query, _service.LastArgument);
            var one = await Controller().GetAIChatConversationById(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(list));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(one));
            Assert.Equal([nameof(IAIChatService.GetAIChatConversationListAsync), nameof(IAIChatService.GetAIChatConversationByIdAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }
        /// <summary>
        /// The model list action calls the service once, passes no argument (the account comes from the token) and answers 200; a refusal maps to 403.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIChatModelList_ServiceAnswers_MapsTheStatus()
        {
            var ok = await Controller().GetAIChatModelList();
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = AIChatMessages.NotAvailableEn };
            var refused = await Controller().GetAIChatModelList();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(ok));
            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(refused));
            Assert.Equal([nameof(IAIChatService.GetAIChatModelListAsync), nameof(IAIChatService.GetAIChatModelListAsync)], _service.Calls);
            Assert.Empty(typeof(AIChatController).GetMethod(nameof(AIChatController.GetAIChatModelList))!.GetParameters());
        }

        /// <summary>
        /// The start action passes the optional body on, and a model the account may not use (422 from the service) answers 422.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAIChatConversation_WithAModel_PassesItOnAndMapsRefusal()
        {
            var input = new AIChatStartConversationDTO { ModelId = 7 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = AIChatMessages.ModelNotAvailable };

            var result = await Controller().StartAIChatConversation(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// The send input carries an optional model id and the request type has no account, diocese, parish or user field.
        /// </summary>
        [Fact]
        public void SendInput_HasAModelIdButNoAccountOrUser()
        {
            var names = typeof(AIChatMessageDTO).GetProperties().Select(property => property.Name).ToList();

            Assert.Contains(nameof(AIChatMessageDTO.ModelId), names);
            Assert.DoesNotContain(names, name => name.Contains("Account", StringComparison.Ordinal) || name.Contains("Diocese", StringComparison.Ordinal) || name.Contains("Parish", StringComparison.Ordinal) || name.Contains("User", StringComparison.Ordinal));
        }

        /// <summary>
        /// The approve and reject actions are POST with their action names and a rate limit.
        /// </summary>
        [Fact]
        public void DecisionActions_HavePostAndTheirNamesAndARateLimit()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIChatController), nameof(AIChatController.ApproveAIChatAction)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIChatController), nameof(AIChatController.RejectAIChatAction)));
            Assert.Equal("ApproveAIChatAction", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.ApproveAIChatAction))[0].Name);
            Assert.Equal("RejectAIChatAction", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.RejectAIChatAction))[0].Name);
            Assert.Single(ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(AIChatController), nameof(AIChatController.ApproveAIChatAction)));
            Assert.Single(ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(AIChatController), nameof(AIChatController.RejectAIChatAction)));
        }

        /// <summary>
        /// The approve action calls the action service once with the bound card and maps the status of its answer (the portal's, as the service mapped it).
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(AIAssistantErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ApproveAIChatAction_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _actions.Answer = new ResultArgs { StatusCode = code, StatusMessage = "the portal's own message" };
            var input = new AIChatActionKeyDTO { Id = 12 };

            var result = await Controller().ApproveAIChatAction(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIActionService.ApproveAIChatActionAsync)], _actions.Calls);
            Assert.Same(input, _actions.LastArgument);
            Assert.Empty(_service.Calls);
        }

        /// <summary>
        /// The reject action calls the action service once with the bound card and maps the answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RejectAIChatAction_ServiceSucceeds_ReturnsOkAndCallsOnce()
        {
            var input = new AIChatActionKeyDTO { Id = 13 };

            var result = await Controller().RejectAIChatAction(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIActionService.RejectAIChatActionAsync)], _actions.Calls);
            Assert.Same(input, _actions.LastArgument);
        }

        /// <summary>
        /// The form list is a GET and the prepare action a POST with a rate limit, each with its action name.
        /// </summary>
        [Fact]
        public void FormActions_HaveTheirVerbsNamesAndTheRateLimit()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatActionFormList)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AIChatController), nameof(AIChatController.PrepareAIChatAction)));
            Assert.Equal("GetAIChatActionFormList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.GetAIChatActionFormList))[0].Name);
            Assert.Equal("PrepareAIChatAction", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AIChatController), nameof(AIChatController.PrepareAIChatAction))[0].Name);
            Assert.Single(ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(AIChatController), nameof(AIChatController.PrepareAIChatAction)));
        }

        /// <summary>
        /// The form list calls the action service once and maps the status of its answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIChatActionFormList_ServiceSucceeds_ReturnsOkAndCallsOnce()
        {
            var result = await Controller().GetAIChatActionFormList();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIActionService.GetAIChatActionFormListAsync)], _actions.Calls);
            Assert.Empty(_service.Calls);
        }

        /// <summary>
        /// The prepare action calls the action service once with the bound form and maps the status of its answer.
        /// </summary>
        /// <param name="code">The status code of the service answer.</param>
        /// <param name="expected">The HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task PrepareAIChatAction_MapsTheStatusOfTheServiceAnswer(int code, int expected)
        {
            _actions.Answer = new ResultArgs { StatusCode = code, StatusMessage = "answer" };
            var input = new AIChatActionPrepareDTO { ActionCode = "CreateAnnouncement" };

            var result = await Controller().PrepareAIChatAction(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAIActionService.PrepareAIChatActionAsync)], _actions.Calls);
            Assert.Same(input, _actions.LastArgument);
            Assert.Empty(_service.Calls);
        }

        /// <summary>
        /// The form body names no user, account, diocese or parish: they come only from the token.
        /// </summary>
        [Fact]
        public void PrepareInput_HasNoAccountOrUser()
        {
            var names = typeof(AIChatActionPrepareDTO).GetProperties().Select(property => property.Name).ToList();

            Assert.DoesNotContain(names, name => name.Contains("Account", StringComparison.Ordinal) || name.Contains("Diocese", StringComparison.Ordinal) || name.Contains("Parish", StringComparison.Ordinal) || name.Contains("User", StringComparison.Ordinal) || name.Contains("Portal", StringComparison.Ordinal));
        }
    }
}
