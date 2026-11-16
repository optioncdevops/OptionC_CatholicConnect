namespace CatholicConnect.Parish.API.Tests.Controllers.DailyReading
{
    /// <summary>
    /// Tests for <see cref="DailyReadingController"/>: the class is protected by the token and the Daily Readings feature (63), no action overrides it or is
    /// anonymous, each action carries its verb, the saves read a JSON body and the other actions the query string, no request carries a parish or an audit
    /// value, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class DailyReadingControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(DailyReadingController.GetDailyReadings), nameof(DailyReadingController.GetDailyReading), nameof(DailyReadingController.SaveDailyReading),
            nameof(DailyReadingController.UpdateDailyReading), nameof(DailyReadingController.DeleteDailyReading)
        ];

        private readonly FakeDailyReadingService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DailyReadingController Create()
        {
            return new DailyReadingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static DailyReadingDTO Form()
        {
            return new DailyReadingDTO { Title = "Advent", ReadingDate = new DateTime(2026, 11, 29), BookName = "Isaiah", BibleVerse = "2:1-5", Content = "Text" };
        }

        /// <summary>The controller requires a token and the Daily Readings feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDailyReadingsFeature()
        {
            var controller = typeof(DailyReadingController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.DailyReadings, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(63, (int)ParishFeature.DailyReadings);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(DailyReadingController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(DailyReadingController), action));
        }

        /// <summary>The controller declares exactly the five actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheFiveActions()
        {
            string[] actions = [.. typeof(DailyReadingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DailyReadingController), nameof(DailyReadingController.GetDailyReadings)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DailyReadingController), nameof(DailyReadingController.GetDailyReading)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DailyReadingController), nameof(DailyReadingController.SaveDailyReading)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DailyReadingController), nameof(DailyReadingController.UpdateDailyReading)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DailyReadingController), nameof(DailyReadingController.DeleteDailyReading)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(DailyReadingController.SaveDailyReading))]
        [InlineData(nameof(DailyReadingController.UpdateDailyReading))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(DailyReadingController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(DailyReadingController.GetDailyReadings))]
        [InlineData(nameof(DailyReadingController.GetDailyReading))]
        [InlineData(nameof(DailyReadingController.DeleteDailyReading))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(DailyReadingController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(DailyReadingDTO), typeof(DailyReadingUpdateDTO), typeof(DailyReadingQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(DailyReadingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new DailyReadingQueryDTO { Search = "Ad" };
            var form = Form();
            var update = new DailyReadingUpdateDTO { Id = 3, Title = "Advent" };

            await controller.GetDailyReadings(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetDailyReading(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.SaveDailyReading(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateDailyReading(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteDailyReading(3);
            Assert.Equal(3, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IDailyReadingService.GetReadingsAsync), nameof(IDailyReadingService.GetReadingAsync), nameof(IDailyReadingService.AddReadingAsync),
                    nameof(IDailyReadingService.UpdateReadingAsync), nameof(IDailyReadingService.DeleteReadingAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveDailyReading_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SaveDailyReading(Form());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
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
                await controller.GetDailyReadings(new DailyReadingQueryDTO()), await controller.GetDailyReading(7), await controller.SaveDailyReading(Form()),
                await controller.UpdateDailyReading(new DailyReadingUpdateDTO { Id = 3 }), await controller.DeleteDailyReading(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
