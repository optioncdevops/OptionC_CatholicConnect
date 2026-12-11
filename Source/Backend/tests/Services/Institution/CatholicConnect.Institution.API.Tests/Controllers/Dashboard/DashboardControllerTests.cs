namespace CatholicConnect.Institution.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: authorized, guarded by the Dashboard right, GET, and the status mapping.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByDashboard()
        {
            var type = typeof(DashboardController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Dashboard, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(DashboardController.GetDashboard)));
        }

        [Fact]
        public async Task GetDashboard_AnswersOk()
        {
            var result = await ActionResults.WithContext(new DashboardController(_service)).GetDashboard();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDashboardService.GetDashboardAsync)], _service.Calls);
        }
    }
}
