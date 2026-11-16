namespace CatholicConnect.Event.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: the class needs a token and no feature right (the dashboard is the home page of every role), the action is a GET, calls the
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
            /// <returns>The configured answer.</returns>
            public Task<ResultArgs> GetDashboardAsync()
            {
                Calls++;
                return Task.FromResult(Answer);
            }
        }

        private readonly FakeDashboardService _service = new();

        private DashboardController Controller()
        {
            return new DashboardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndHasNoFeatureRight()
        {
            Assert.NotNull(typeof(DashboardController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(DashboardController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(DashboardController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void GetDashboard_IsAGetAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DashboardController), nameof(DashboardController.GetDashboard)));
        }

        [Fact]
        public async Task GetDashboard_ServiceSucceeds_ReturnsOkAndCallsTheServiceOnce()
        {
            var result = await Controller().GetDashboard();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(1, _service.Calls);
        }

        [Fact]
        public async Task GetDashboard_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetDashboard();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetDashboard_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetDashboard();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }
    }
}
