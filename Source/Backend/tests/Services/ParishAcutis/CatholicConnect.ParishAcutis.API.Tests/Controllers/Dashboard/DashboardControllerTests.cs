namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: signed in is enough (no menu feature), the action calls its service method once and maps the status.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        [Fact]
        public void Class_RequiresATokenButNoFeature()
        {
            Assert.NotNull(typeof(DashboardController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(DashboardController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(DashboardController), nameof(DashboardController.GetDashboardSummary)));
        }

        [Fact]
        public void GetDashboardSummary_IsAGetAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DashboardController), nameof(DashboardController.GetDashboardSummary)));
        }

        [Fact]
        public async Task GetDashboardSummary_ServiceSucceeds_ReturnsOk()
        {
            var result = await new DashboardController(_service).GetDashboardSummary();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDashboardService.GetDashboardSummaryAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetDashboardSummary_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new DashboardController(_service).GetDashboardSummary();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetDashboardSummary_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new DashboardController(_service).GetDashboardSummary();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }
    }
}
