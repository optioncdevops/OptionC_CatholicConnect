namespace CatholicConnect.AIAssistant.API.Tests.Controllers.AICustomer
{
    /// <summary>
    /// Tests for <see cref="AICustomerController"/> and <see cref="AICustomerUserController"/>: both classes are protected by the token and the AI Customers staff right, each action
    /// has its verb, calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer, and no input type carries an audit column.
    /// </summary>
    public class AICustomerControllerTests
    {
        private readonly FakeAICustomerService _service = new();
        private readonly FakeAIKeyTestService _testService = new();
        private readonly FakeAICustomerUserService _userService = new();

        private AICustomerController Controller()
        {
            return new AICustomerController(_service, _testService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private AICustomerUserController UserController()
        {
            return new AICustomerUserController(_userService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// Both controllers need a signed-in user and the staff right on the AI Customers page (menu feature 20).
        /// </summary>
        [Fact]
        public void Classes_RequireATokenAndTheCustomersRight()
        {
            foreach (var type in new[] { typeof(AICustomerController), typeof(AICustomerUserController) })
            {
                Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
                Assert.Equal(AIAssistantFeature.Customers, type.GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            }

            Assert.Equal(20, (int)AIAssistantFeature.Customers);
        }

        /// <summary>
        /// Each action answers to its HTTP verb.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerController), nameof(AICustomerController.GetAICustomerList)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerController), nameof(AICustomerController.GetAICustomerById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerController), nameof(AICustomerController.SaveAICustomer)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AICustomerController), nameof(AICustomerController.UpdateAICustomer)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerUserController), nameof(AICustomerUserController.GetAICustomerUserList)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerUserController), nameof(AICustomerUserController.SaveAICustomerUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AICustomerUserController), nameof(AICustomerUserController.UpdateAICustomerUser)));
        }

        /// <summary>
        /// No input type carries an audit column, the key value or a cipher: the signed-in user is never taken from the request.
        /// </summary>
        [Fact]
        public void Inputs_DoNotAcceptAnAuditValueFromTheRequest()
        {
            Type[] inputs = [typeof(AICustomerDTO), typeof(AICustomerUpdateDTO), typeof(AICustomerKeyDTO), typeof(AICustomerQueryDTO), typeof(AICustomerUserDTO), typeof(AICustomerUserSetDTO), typeof(AICustomerUserQueryDTO)];
            foreach (var type in inputs)
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("GrantedBy", names);
                Assert.DoesNotContain("RevokedBy", names);
                Assert.DoesNotContain("ApiKey", names);
            }
        }

        /// <summary>
        /// A successful list answers 200 and passes the query on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new AICustomerQueryDTO { PageNumber = 2, PageSize = 5, Search = "St", SortBy = "TenantName" };

            var result = await Controller().GetAICustomerList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.GetAICustomerListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>
        /// A request without a user answers 401.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerList_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetAICustomerList(new AICustomerQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A successful read answers 200 and passes the key on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerById_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new AICustomerKeyDTO { Id = 4 };

            var result = await Controller().GetAICustomerById(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.GetAICustomerByIdAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }

        /// <summary>
        /// A missing account answers 404.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetAICustomerById(new AICustomerKeyDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A created customer answers 201 and passes the input on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomer_ServiceCreates_Returns201AndPassesTheInput()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese, DioceseId = 1 };

            var result = await Controller().SaveAICustomer(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.AddAICustomerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// A duplicate answers 409.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomer_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = AICustomerMessages.AlreadyExists };

            var result = await Controller().SaveAICustomer(new AICustomerDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A successful update answers 200 and passes the input on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomer_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new AICustomerUpdateDTO { Id = 4 };

            var result = await Controller().UpdateAICustomer(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.UpdateAICustomerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// A successful user list answers 200 and passes the query on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAICustomerUserList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new AICustomerUserQueryDTO { AccountId = 4 };

            var result = await UserController().GetAICustomerUserList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerUserService.GetAICustomerUserListAsync)], _userService.Calls);
            Assert.Same(query, _userService.LastArgument);
        }

        /// <summary>
        /// Saving the set answers 200 and passes the input on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAICustomerUsers_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new AICustomerUserSetDTO { AccountId = 4, UserIds = [111] };

            var result = await UserController().SaveAICustomerUsers(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerUserService.SaveAICustomerUsersAsync)], _userService.Calls);
            Assert.Same(input, _userService.LastArgument);
        }

        /// <summary>
        /// A user outside the scope answers 404.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAICustomerUser_ServiceAnswersNotFound_Returns404()
        {
            _userService.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = AICustomerMessages.UserNotInScope };
            var input = new AICustomerUserDTO { AccountId = 4, UserId = 211, IsAllowed = true };

            var result = await UserController().UpdateAICustomerUser(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerUserService.UpdateAICustomerUserAsync)], _userService.Calls);
            Assert.Same(input, _userService.LastArgument);
        }
        /// <summary>
        /// The model option list is a GET named GetAIAccountModelOptionList; it calls the service once with the bound query and maps the status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAccountModelOptionList_ServiceAnswers_MapsTheStatus()
        {
            var query = new AIAccountModelOptionQueryDTO { ProviderId = 1 };

            var result = await Controller().GetAIAccountModelOptionList(query);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerController), nameof(AICustomerController.GetAIAccountModelOptionList)));
            Assert.Equal("GetAIAccountModelOptionList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerController), nameof(AICustomerController.GetAIAccountModelOptionList))[0].Name);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.GetAIAccountModelOptionListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>
        /// The key list is a GET named GetAIAccountKeyList; it calls the service once with the bound query and maps the status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIAccountKeyList_ServiceAnswers_MapsTheStatus()
        {
            var query = new AIAccountKeyQueryDTO { AccountId = 5 };

            var result = await Controller().GetAIAccountKeyList(query);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AICustomerController), nameof(AICustomerController.GetAIAccountKeyList)));
            Assert.Equal("GetAIAccountKeyList", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerController), nameof(AICustomerController.GetAIAccountKeyList))[0].Name);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.GetAIAccountKeyListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>
        /// Linking a platform key is a POST named AddAIAccountPlatformKey (the write right applies to every non-GET verb); it calls the service once with the bound body and maps a 201 and a 422.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddAIAccountPlatformKey_ServiceAnswers_MapsTheStatus()
        {
            var input = new AIAccountPlatformKeyDTO { AccountId = 5, CredentialId = 8 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var created = await Controller().AddAIAccountPlatformKey(input);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = AICustomerMessages.PlatformKeyNotActive };
            var refused = await Controller().AddAIAccountPlatformKey(input);

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AICustomerController), nameof(AICustomerController.AddAIAccountPlatformKey)));
            Assert.Equal("AddAIAccountPlatformKey", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerController), nameof(AICustomerController.AddAIAccountPlatformKey))[0].Name);
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
            Assert.Equal([nameof(IAICustomerService.AddAIAccountPlatformKeyAsync), nameof(IAICustomerService.AddAIAccountPlatformKeyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// Switching a platform key link is a PUT named UpdateAIAccountPlatformKey; it calls the service once with the bound body and maps the status; neither key input carries an audit column.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIAccountPlatformKey_ServiceAnswers_MapsTheStatus()
        {
            var input = new AIAccountPlatformKeyUpdateDTO { AccountId = 5, CredentialId = 8, IsActive = false };

            var result = await Controller().UpdateAIAccountPlatformKey(input);

            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AICustomerController), nameof(AICustomerController.UpdateAIAccountPlatformKey)));
            Assert.Equal("UpdateAIAccountPlatformKey", ActionResults.AttributesOf<ActionNameAttribute>(typeof(AICustomerController), nameof(AICustomerController.UpdateAIAccountPlatformKey))[0].Name);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAICustomerService.UpdateAIAccountPlatformKeyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            foreach (var type in new[] { typeof(AIAccountPlatformKeyDTO), typeof(AIAccountPlatformKeyUpdateDTO), typeof(AIAccountKeyQueryDTO) })
            {
                Assert.DoesNotContain(type.GetProperties(), property => property.Name is "CreatedBy" or "UpdatedBy");
            }
        }

        /// <summary>
        /// The save and update inputs carry the models of the customer (ModelIds, DefaultModelId) from the shared base and no audit column.
        /// </summary>
        [Fact]
        public void SaveAndUpdateInputs_CarryTheModelsFromTheBase()
        {
            foreach (var type in new[] { typeof(AICustomerDTO), typeof(AICustomerUpdateDTO) })
            {
                Assert.NotNull(type.GetProperty(nameof(AICustomerBaseDTO.ModelIds)));
                Assert.NotNull(type.GetProperty(nameof(AICustomerBaseDTO.DefaultModelId)));
                Assert.DoesNotContain(type.GetProperties(), property => property.Name is "CreatedBy" or "UpdatedBy");
            }
        }
    }
}
