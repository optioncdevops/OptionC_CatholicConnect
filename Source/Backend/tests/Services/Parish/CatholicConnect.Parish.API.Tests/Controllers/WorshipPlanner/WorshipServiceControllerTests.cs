namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipServiceController"/>: the class is protected by the token and the Worship Services feature (92), no action overrides it or is
    /// anonymous, each action carries its verb and its action name, the saves read a JSON body and the other actions the query string (or nothing), no request
    /// carries a parish or an audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP
    /// answer (the add and the clone answer 201).
    /// </summary>
    public class WorshipServiceControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(WorshipServiceController.GetWorshipServices), nameof(WorshipServiceController.GetWorshipService), nameof(WorshipServiceController.GetWorshipServiceOptions),
            nameof(WorshipServiceController.SaveWorshipService), nameof(WorshipServiceController.CloneWorshipService), nameof(WorshipServiceController.UpdateWorshipService),
            nameof(WorshipServiceController.DeleteWorshipService)
        ];

        private readonly FakeWorshipServiceService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private WorshipServiceController Create()
        {
            return new WorshipServiceController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static WorshipServiceDTO Form()
        {
            return new WorshipServiceDTO { Title = "Sunday Mass", ServiceDate = new DateTime(2026, 11, 29), StartsAt = new TimeSpan(9, 0, 0), EndsAt = new TimeSpan(10, 0, 0), Place = "Main Church" };
        }

        /// <summary>The controller requires a token and the Worship Services feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheWorshipServicesFeature()
        {
            var controller = typeof(WorshipServiceController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.WorshipServices, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(92, (int)ParishFeature.WorshipServices);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(WorshipServiceController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(WorshipServiceController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(WorshipServiceController), action)).Name);
        }

        /// <summary>The controller declares exactly the seven actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSevenActions()
        {
            string[] actions = [.. typeof(WorshipServiceController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipServices)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipService)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipServiceOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.SaveWorshipService)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.CloneWorshipService)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.UpdateWorshipService)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(WorshipServiceController), nameof(WorshipServiceController.DeleteWorshipService)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(WorshipServiceController.SaveWorshipService))]
        [InlineData(nameof(WorshipServiceController.CloneWorshipService))]
        [InlineData(nameof(WorshipServiceController.UpdateWorshipService))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(WorshipServiceController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The list, the read and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(WorshipServiceController.GetWorshipServices))]
        [InlineData(nameof(WorshipServiceController.GetWorshipService))]
        [InlineData(nameof(WorshipServiceController.DeleteWorshipService))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(WorshipServiceController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The options read takes no value: the default times are the token's parish.</summary>
        [Fact]
        public void Options_TakesNoValue()
        {
            Assert.Empty(typeof(WorshipServiceController).GetMethod(nameof(WorshipServiceController.GetWorshipServiceOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(WorshipServiceBaseDTO), typeof(WorshipServiceDTO), typeof(WorshipServiceUpdateDTO), typeof(WorshipServiceCloneDTO), typeof(WorshipServiceQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("TemplatedAt", names);
            Assert.All(
                typeof(WorshipServiceController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new WorshipServiceQueryDTO { Search = "Sun", SortBy = WorshipPlannerLimits.SortByTitle };
            var form = Form();
            var clone = new WorshipServiceCloneDTO { SourceId = 3, Title = "Sunday Mass Copy" };
            var update = new WorshipServiceUpdateDTO { Id = 3, Title = "Sunday Mass", IsTemplate = true };

            await controller.GetWorshipServices(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetWorshipService(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.GetWorshipServiceOptions();
            Assert.Null(_service.LastArgument);
            await controller.SaveWorshipService(form);
            Assert.Same(form, _service.LastArgument);
            await controller.CloneWorshipService(clone);
            Assert.Same(clone, _service.LastArgument);
            await controller.UpdateWorshipService(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteWorshipService(4);
            Assert.Equal(4, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IWorshipServiceService.GetServicesAsync), nameof(IWorshipServiceService.GetServiceAsync), nameof(IWorshipServiceService.GetOptionsAsync),
                    nameof(IWorshipServiceService.AddServiceAsync), nameof(IWorshipServiceService.CloneServiceAsync), nameof(IWorshipServiceService.UpdateServiceAsync),
                    nameof(IWorshipServiceService.DeleteServiceAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add and the clone answer 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAndClone_Created_Return201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var controller = Create();

            IActionResult[] results = [await controller.SaveWorshipService(Form()), await controller.CloneWorshipService(new WorshipServiceCloneDTO { SourceId = 3 })];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetWorshipServices(new WorshipServiceQueryDTO()), await controller.GetWorshipService(3), await controller.GetWorshipServiceOptions(),
                await controller.SaveWorshipService(Form()), await controller.CloneWorshipService(new WorshipServiceCloneDTO { SourceId = 3 }),
                await controller.UpdateWorshipService(new WorshipServiceUpdateDTO { Id = 3 }), await controller.DeleteWorshipService(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
