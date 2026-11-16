namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipServiceItemController"/>: the class is protected by the token and the Worship Services feature (92), no action overrides it or
    /// is anonymous, each action carries its verb and its action name, the saves read a JSON body and the other actions the query string, no request carries a
    /// parish or an audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class WorshipServiceItemControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(WorshipServiceItemController.GetWorshipServiceItems), nameof(WorshipServiceItemController.GetWorshipServiceItem),
            nameof(WorshipServiceItemController.GetWorshipServiceItemOptions), nameof(WorshipServiceItemController.SaveWorshipServiceItem),
            nameof(WorshipServiceItemController.UpdateWorshipServiceItem), nameof(WorshipServiceItemController.DeleteWorshipServiceItem)
        ];

        private readonly FakeWorshipServiceItemService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private WorshipServiceItemController Create()
        {
            return new WorshipServiceItemController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static WorshipServiceItemDTO Form()
        {
            return new WorshipServiceItemDTO { ServiceId = 3, Title = "Entrance Hymn", Duration = "5 Minutes", OrderNo = 1, TeamId = 4, LedBy = "Choir", StatusId = 1, SongIds = [5, 6] };
        }

        /// <summary>The controller requires a token and the Worship Services feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheWorshipServicesFeature()
        {
            var controller = typeof(WorshipServiceItemController);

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
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(WorshipServiceItemController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(WorshipServiceItemController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(WorshipServiceItemController), action)).Name);
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(WorshipServiceItemController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipServiceItemController), nameof(WorshipServiceItemController.GetWorshipServiceItems)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipServiceItemController), nameof(WorshipServiceItemController.GetWorshipServiceItem)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipServiceItemController), nameof(WorshipServiceItemController.GetWorshipServiceItemOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(WorshipServiceItemController), nameof(WorshipServiceItemController.SaveWorshipServiceItem)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(WorshipServiceItemController), nameof(WorshipServiceItemController.UpdateWorshipServiceItem)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(WorshipServiceItemController), nameof(WorshipServiceItemController.DeleteWorshipServiceItem)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(WorshipServiceItemController.SaveWorshipServiceItem))]
        [InlineData(nameof(WorshipServiceItemController.UpdateWorshipServiceItem))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(WorshipServiceItemController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(WorshipServiceItemController.GetWorshipServiceItems))]
        [InlineData(nameof(WorshipServiceItemController.GetWorshipServiceItem))]
        [InlineData(nameof(WorshipServiceItemController.GetWorshipServiceItemOptions))]
        [InlineData(nameof(WorshipServiceItemController.DeleteWorshipServiceItem))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(WorshipServiceItemController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(WorshipServiceItemBaseDTO), typeof(WorshipServiceItemDTO), typeof(WorshipServiceItemUpdateDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("ServiceId", typeof(WorshipServiceItemUpdateDTO).GetProperties().Select(property => property.Name));
            Assert.All(
                typeof(WorshipServiceItemController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = Form();
            var update = new WorshipServiceItemUpdateDTO { Id = 9, Title = "Gloria", Duration = "3 Minutes", OrderNo = 2, TeamId = 4, LedBy = "Choir", StatusId = 2 };

            await controller.GetWorshipServiceItems(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.GetWorshipServiceItem(9);
            Assert.Equal(9, _service.LastArgument);
            await controller.GetWorshipServiceItemOptions(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.SaveWorshipServiceItem(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateWorshipServiceItem(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteWorshipServiceItem(9);
            Assert.Equal(9, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IWorshipServiceItemService.GetItemsAsync), nameof(IWorshipServiceItemService.GetItemAsync), nameof(IWorshipServiceItemService.GetOptionsAsync),
                    nameof(IWorshipServiceItemService.AddItemAsync), nameof(IWorshipServiceItemService.UpdateItemAsync), nameof(IWorshipServiceItemService.DeleteItemAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveWorshipServiceItem_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };

            var result = await Create().SaveWorshipServiceItem(Form());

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
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetWorshipServiceItems(3), await controller.GetWorshipServiceItem(9), await controller.GetWorshipServiceItemOptions(3),
                await controller.SaveWorshipServiceItem(Form()), await controller.UpdateWorshipServiceItem(new WorshipServiceItemUpdateDTO { Id = 9 }),
                await controller.DeleteWorshipServiceItem(9)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
