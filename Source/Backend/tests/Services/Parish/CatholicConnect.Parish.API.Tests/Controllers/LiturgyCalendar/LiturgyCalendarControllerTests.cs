namespace CatholicConnect.Parish.API.Tests.Controllers.LiturgyCalendar
{
    /// <summary>
    /// Tests for <see cref="LiturgyCalendarController"/>: the class is protected by the token and the Liturgy Calendar feature (58), its only action is a GET
    /// that is not anonymous and reads the range from the query string, the query carries no parish or audit value, the action calls its service method once
    /// with the query and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class LiturgyCalendarControllerTests
    {
        private readonly FakeLiturgyCalendarService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private LiturgyCalendarController Create()
        {
            return new LiturgyCalendarController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid query: one month.</summary>
        /// <returns>The query.</returns>
        private static LiturgyCalendarQueryDTO Query()
        {
            return new LiturgyCalendarQueryDTO { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };
        }

        /// <summary>The controller requires a token and the Liturgy Calendar feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheLiturgyCalendarFeature()
        {
            var controller = typeof(LiturgyCalendarController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.LiturgyCalendar, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(58, (int)ParishFeature.LiturgyCalendar);
        }

        /// <summary>The controller declares the calendar read only, a GET that keeps the class feature and is not anonymous.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheCalendarRead()
        {
            string[] actions = [.. typeof(LiturgyCalendarController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(LiturgyCalendarController.GetLiturgyCalendar)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiturgyCalendarController), nameof(LiturgyCalendarController.GetLiturgyCalendar)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(LiturgyCalendarController), nameof(LiturgyCalendarController.GetLiturgyCalendar)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(LiturgyCalendarController), nameof(LiturgyCalendarController.GetLiturgyCalendar)));
        }

        /// <summary>The read takes the range from the query string.</summary>
        [Fact]
        public void GetLiturgyCalendar_ReadsTheQueryString()
        {
            Assert.NotNull(typeof(LiturgyCalendarController).GetMethod(nameof(LiturgyCalendarController.GetLiturgyCalendar))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The query carries no parish, user or audit value.</summary>
        [Fact]
        public void Query_DoesNotCarryAParishOrAnAuditValue()
        {
            string[] names = [.. typeof(LiturgyCalendarQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["FromDate", "ToDate"], names.Order());
            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
        }

        /// <summary>The read passes the query to its service method once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetLiturgyCalendar_PassesTheQuery()
        {
            var query = Query();

            await Create().GetLiturgyCalendar(query);

            Assert.Same(query, _service.LastArgument);
            Assert.Equal([nameof(ILiturgyCalendarService.GetCalendarAsync)], _service.Calls);
        }

        /// <summary>The read maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetLiturgyCalendar_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetLiturgyCalendar(Query());

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
