namespace CatholicConnect.Seminary.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: the class needs a token and the right on the Dashboard, the read needs no permission group, the action calls its service method once
    /// and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        private DashboardController Controller()
        {
            return new DashboardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnTheDashboard()
        {
            ControllerAccess.AssertClassAccess(typeof(DashboardController), SeminaryFeature.Dashboard);
        }

        [Fact]
        public void GetDashboard_NeedsNoGroup()
        {
            Assert.Equal(PermissionGroup.None, ControllerAccess.GroupOf(typeof(DashboardController), nameof(DashboardController.GetDashboard)));
        }

        [Fact]
        public async Task GetDashboard_CallsTheServiceOnceAndAnswers200()
        {
            var result = await Controller().GetDashboard();

            Assert.Equal(1, _service.Calls);
            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
        }

        [Fact]
        public async Task GetDashboard_Failure_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetDashboard();

            Assert.Equal(StatusCodes.Status500InternalServerError, StatusOf(result));
        }
    }
}
