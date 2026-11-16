namespace CatholicConnect.Diocese.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: token and the Dashboard feature required, the one action is a GET that calls its service method once and maps the status of the ResultArgs to
    /// the HTTP answer.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheDashboardFeature()
        {
            Assert.NotNull(typeof(DashboardController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Dashboard, typeof(DashboardController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(1, (int)DioceseFeature.Dashboard);
        }

        [Fact]
        public void Controller_HasOnlyTheGetDashboardGetAction()
        {
            string[] actions = [.. typeof(DashboardController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(DashboardController.GetDashboard)], actions);
            Assert.Contains(typeof(DashboardController).GetMethod(nameof(DashboardController.GetDashboard))!.GetCustomAttributes(), attribute => attribute is HttpGetAttribute);
        }

        [Fact]
        public async Task GetDashboard_ServiceSucceeds_ReturnsOkAndCallsTheServiceOnce()
        {
            var result = await new DashboardController(_service).GetDashboard();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDashboardService.GetDashboardAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDashboard_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new DashboardController(_service).GetDashboard();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
