namespace CatholicConnect.Parish.API.Tests.Controllers.ClusterDashboard
{
    /// <summary>
    /// Tests for <see cref="ClusterDashboardController"/>: the class is protected by the token and the Cluster Dashboard feature (129), its one action is a GET bound
    /// from the query string, calls the service once with the query and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ClusterDashboardControllerTests
    {
        private readonly FakeClusterDashboardService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ClusterDashboardController Create()
        {
            return new ClusterDashboardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Cluster Dashboard feature; its only action is a GET with a query DTO, not anonymous.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheClusterDashboardFeature()
        {
            var controller = typeof(ClusterDashboardController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.ClusterDashboard, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(129, (int)ParishFeature.ClusterDashboard);
            Assert.Equal([nameof(ClusterDashboardController.GetClusterDashboard)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(ClusterDashboardController.GetClusterDashboard)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, nameof(ClusterDashboardController.GetClusterDashboard)));
            Assert.NotNull(controller.GetMethod(nameof(ClusterDashboardController.GetClusterDashboard))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>GetClusterDashboard passes the query to the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetClusterDashboard_PassesTheQuery()
        {
            var query = new ClusterDashboardQueryDTO { FilterParishId = 15, DateFrom = new DateTime(2026, 1, 1), DateTo = new DateTime(2026, 12, 8) };

            await Create().GetClusterDashboard(query);

            Assert.Equal([nameof(IClusterDashboardService.GetClusterDashboardAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>GetClusterDashboard maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetClusterDashboard_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.Success };

            var result = await Create().GetClusterDashboard(new ClusterDashboardQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
