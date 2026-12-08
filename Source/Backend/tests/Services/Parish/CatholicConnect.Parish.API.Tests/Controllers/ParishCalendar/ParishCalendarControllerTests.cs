namespace CatholicConnect.Parish.API.Tests.Controllers.ParishCalendar
{
    /// <summary>
    /// Tests for <see cref="ParishCalendarController"/>: the class is protected by the token and the Parish Calendar feature (58), each action has its verb,
    /// binds its input from the right place, calls its service method once with it and maps the status of the ResultArgs to the HTTP answer; the inputs carry no
    /// parish or audit value.
    /// </summary>
    public class ParishCalendarControllerTests
    {
        private readonly FakeParishCalendarService _service = new();

        /// <summary>Gets every action with its HTTP verb attribute.</summary>
        public static TheoryData<string, Type> Verbs { get; } = new()
        {
            { nameof(ParishCalendarController.GetParishCalendar), typeof(HttpGetAttribute) },
            { nameof(ParishCalendarController.GetParishCalendarOptions), typeof(HttpGetAttribute) },
            { nameof(ParishCalendarController.GetCalendarItem), typeof(HttpGetAttribute) },
            { nameof(ParishCalendarController.SaveCalendarItem), typeof(HttpPostAttribute) },
            { nameof(ParishCalendarController.UpdateCalendarItem), typeof(HttpPutAttribute) },
            { nameof(ParishCalendarController.DeleteCalendarItem), typeof(HttpDeleteAttribute) }
        };

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ParishCalendarController Create()
        {
            return new ParishCalendarController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Parish Calendar feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheParishCalendarFeature()
        {
            var controller = typeof(ParishCalendarController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.ParishCalendar, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        /// <summary>Each action has its verb, keeps the class feature and is not anonymous.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="verb">The expected verb attribute.</param>
        [Theory]
        [MemberData(nameof(Verbs))]
        public void Action_HasItsVerbAndIsNotAnonymous(string action, Type verb)
        {
            var method = typeof(ParishCalendarController).GetMethod(action)!;

            Assert.NotNull(method.GetCustomAttribute(verb));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ParishCalendarController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParishCalendarController), action));
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresTheSixActions()
        {
            string[] actions = [.. typeof(ParishCalendarController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name).Order()];

            Assert.Equal([.. Verbs.Select(row => (string)row[0]).Order()], actions);
        }

        /// <summary>The reads bind from the query string, the saves from the body.</summary>
        [Fact]
        public void Actions_BindFromTheRightPlace()
        {
            Assert.NotNull(typeof(ParishCalendarController).GetMethod(nameof(ParishCalendarController.GetParishCalendar))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(ParishCalendarController).GetMethod(nameof(ParishCalendarController.GetCalendarItem))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(ParishCalendarController).GetMethod(nameof(ParishCalendarController.DeleteCalendarItem))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(ParishCalendarController).GetMethod(nameof(ParishCalendarController.SaveCalendarItem))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(ParishCalendarController).GetMethod(nameof(ParishCalendarController.UpdateCalendarItem))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The inputs carry no parish, user or audit value.</summary>
        /// <param name="type">The input type.</param>
        [Theory]
        [InlineData(typeof(ParishCalendarQueryDTO))]
        [InlineData(typeof(CalendarItemDTO))]
        [InlineData(typeof(CalendarItemUpdateDTO))]
        public void Input_DoesNotCarryAParishOrAnAuditValue(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            string[] names = [.. type.GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
        }

        /// <summary>Each action calls its service method once with its argument.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_PassTheirArgumentToTheService()
        {
            var query = new ParishCalendarQueryDTO { FromDate = new DateTime(2026, 11, 29), ToDate = new DateTime(2027, 1, 9) };
            var item = new CalendarItemDTO { CategoryId = 2, Title = "Bible Study" };
            var update = new CalendarItemUpdateDTO { Id = 4, CategoryId = 2, Title = "Bible Study" };
            var controller = Create();

            await controller.GetParishCalendar(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetParishCalendarOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetCalendarItem(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.SaveCalendarItem(item);
            Assert.Same(item, _service.LastArgument);
            await controller.UpdateCalendarItem(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteCalendarItem(8);
            Assert.Equal(8, _service.LastArgument);

            Assert.Equal(
                [nameof(IParishCalendarService.GetCalendarAsync), nameof(IParishCalendarService.GetCategoriesAsync), nameof(IParishCalendarService.GetCalendarItemAsync),
                 nameof(IParishCalendarService.AddCalendarItemAsync), nameof(IParishCalendarService.UpdateCalendarItemAsync), nameof(IParishCalendarService.DeleteCalendarItemAsync)],
                _service.Calls);
        }

        /// <summary>The save maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveCalendarItem_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().SaveCalendarItem(new CalendarItemDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The calendar read maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetParishCalendar_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetParishCalendar(new ParishCalendarQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
