namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="RehearsalController"/>: the class is protected by the token and the Worship Services feature (92), no action overrides it or is
    /// anonymous, each action carries its verb and its action name, the saves read a JSON body and the other actions the query string, no request carries a
    /// parish or an audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class RehearsalControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(RehearsalController.GetRehearsals), nameof(RehearsalController.GetRehearsal), nameof(RehearsalController.GetRehearsalOptions),
            nameof(RehearsalController.SaveRehearsal), nameof(RehearsalController.UpdateRehearsal), nameof(RehearsalController.DeleteRehearsal)
        ];

        private readonly FakeRehearsalService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private RehearsalController Create()
        {
            return new RehearsalController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static RehearsalDTO Form()
        {
            return new RehearsalDTO { ServiceId = 3, ItemId = 9, Title = "Choir Practice", RehearsalDate = new DateTime(2026, 11, 27), StatusId = 1 };
        }

        /// <summary>The controller requires a token and the Worship Services feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheWorshipServicesFeature()
        {
            var controller = typeof(RehearsalController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.WorshipServices, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(RehearsalController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(RehearsalController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(RehearsalController), action)).Name);
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(RehearsalController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RehearsalController), nameof(RehearsalController.GetRehearsals)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RehearsalController), nameof(RehearsalController.GetRehearsal)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RehearsalController), nameof(RehearsalController.GetRehearsalOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(RehearsalController), nameof(RehearsalController.SaveRehearsal)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RehearsalController), nameof(RehearsalController.UpdateRehearsal)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(RehearsalController), nameof(RehearsalController.DeleteRehearsal)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(RehearsalController.SaveRehearsal))]
        [InlineData(nameof(RehearsalController.UpdateRehearsal))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(RehearsalController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(RehearsalController.GetRehearsals))]
        [InlineData(nameof(RehearsalController.GetRehearsal))]
        [InlineData(nameof(RehearsalController.GetRehearsalOptions))]
        [InlineData(nameof(RehearsalController.DeleteRehearsal))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(RehearsalController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value, and the edit form does not move the rehearsal to another service.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(RehearsalBaseDTO), typeof(RehearsalDTO), typeof(RehearsalUpdateDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("ServiceId", typeof(RehearsalUpdateDTO).GetProperties().Select(property => property.Name));
            Assert.All(
                typeof(RehearsalController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = Form();
            var update = new RehearsalUpdateDTO { Id = 11, ItemId = 9, Title = "Choir Practice", RehearsalDate = new DateTime(2026, 11, 27), StatusId = 2 };

            await controller.GetRehearsals(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.GetRehearsal(11);
            Assert.Equal(11, _service.LastArgument);
            await controller.GetRehearsalOptions(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.SaveRehearsal(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateRehearsal(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteRehearsal(11);
            Assert.Equal(11, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IRehearsalService.GetRehearsalsAsync), nameof(IRehearsalService.GetRehearsalAsync), nameof(IRehearsalService.GetOptionsAsync),
                    nameof(IRehearsalService.AddRehearsalAsync), nameof(IRehearsalService.UpdateRehearsalAsync), nameof(IRehearsalService.DeleteRehearsalAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveRehearsal_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 11 };

            var result = await Create().SaveRehearsal(Form());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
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
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetRehearsals(3), await controller.GetRehearsal(11), await controller.GetRehearsalOptions(3), await controller.SaveRehearsal(Form()),
                await controller.UpdateRehearsal(new RehearsalUpdateDTO { Id = 11 }), await controller.DeleteRehearsal(11)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
