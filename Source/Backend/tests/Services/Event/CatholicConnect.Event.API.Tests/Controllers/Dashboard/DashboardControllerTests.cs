namespace CatholicConnect.Event.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: the class needs a token, the dashboard action needs the Home right and the calendar action the Events Calendar right (D59), the action is a GET, calls the
    /// service once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class DashboardControllerTests
    {
        /// <summary>
        /// Hand-written fake of the dashboard service: records the calls and answers the configured ResultArgs.
        /// </summary>
        private sealed class FakeDashboardService: IDashboardService
        {
            /// <summary>
            /// Gets or sets the answer of the service.
            /// </summary>
            public ResultArgs Answer { get; set; } = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

            /// <summary>
            /// Gets the number of calls of GetDashboardAsync.
            /// </summary>
            public int Calls { get; private set; }

            /// <summary>
            /// Counts the call and returns the configured answer.
            /// </summary>
            /// <param name="query">The month filter.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetDashboardAsync(DashboardQueryDTO query)
            {
                Calls++;
                return Task.FromResult(Answer);
            }

            /// <summary>
            /// Gets the number of calls of GetCalendarAsync.
            /// </summary>
            public int CalendarCalls { get; private set; }

            /// <summary>
            /// Gets the query of the last call of GetCalendarAsync.
            /// </summary>
            public CalendarQueryDTO? LastQuery { get; private set; }

            /// <summary>
            /// Counts the call, keeps the query and returns the configured answer.
            /// </summary>
            /// <param name="query">The window of dates.</param>
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetCalendarAsync(CalendarQueryDTO query)
            {
                CalendarCalls++;
                LastQuery = query;
                return Task.FromResult(Answer);
            }
        }

        private readonly FakeDashboardService _service = new();

        private DashboardController Controller()
        {
            return new DashboardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndHasNoClassWideFeatureRight()
        {
            Assert.NotNull(typeof(DashboardController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(DashboardController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(DashboardController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void GetDashboard_NeedsTheHomeRight()
        {
            var attribute = typeof(DashboardController).GetMethod(nameof(DashboardController.GetDashboard))!.GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(EventFeature.Home, attribute.Feature);
        }

        [Fact]
        public void GetCalendar_NeedsTheEventsCalendarRight()
        {
            var attribute = typeof(DashboardController).GetMethod(nameof(DashboardController.GetCalendar))!.GetCustomAttribute<FeatureAccessAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(EventFeature.EventsCalendar, attribute.Feature);
        }

        [Fact]
        public void GetDashboard_IsAGetAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DashboardController), nameof(DashboardController.GetDashboard)));
        }

        [Fact]
        public async Task GetDashboard_ServiceSucceeds_ReturnsOkAndCallsTheServiceOnce()
        {
            var result = await Controller().GetDashboard(new DashboardQueryDTO());

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(1, _service.Calls);
        }

        [Fact]
        public void GetDashboard_TakesTheMonthFilterFromTheQueryString()
        {
            var parameter = Assert.Single(typeof(DashboardController).GetMethod(nameof(DashboardController.GetDashboard))!.GetParameters());

            Assert.Equal(typeof(DashboardQueryDTO), parameter.ParameterType);
            Assert.Single(parameter.GetCustomAttributes(typeof(FromQueryAttribute), false));
        }

        [Fact]
        public async Task GetDashboard_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetDashboard(new DashboardQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetDashboard_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetDashboard(new DashboardQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public void GetCalendar_IsAGetAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DashboardController), nameof(DashboardController.GetCalendar)));
        }

        [Fact]
        public async Task GetCalendar_ServiceSucceeds_ReturnsOkAndPassesTheQueryOnce()
        {
            var query = new CalendarQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30) };

            var result = await Controller().GetCalendar(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(1, _service.CalendarCalls);
            Assert.Same(query, _service.LastQuery);
        }

        [Fact]
        public async Task GetCalendar_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetCalendar(new CalendarQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetCalendar_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetCalendar(new CalendarQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }
    }
}
