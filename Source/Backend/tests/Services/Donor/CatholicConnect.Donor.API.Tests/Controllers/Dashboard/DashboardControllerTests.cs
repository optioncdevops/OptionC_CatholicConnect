namespace CatholicConnect.Donor.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests of DashboardController: a token on the class, each action a GET with its own role (Donor, Admin, SuperAdmin, Donor) and its action
    /// name, no input that could name a user or an organisation, the one-line delegation to the service and the status mapping.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DashboardController Controller()
        {
            return new DashboardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and carries no class role; the four actions are GETs, none anonymous and none with a parameter.</summary>
        [Fact]
        public void Class_NeedsATokenWithFourParameterlessGets()
        {
            var controller = typeof(DashboardController);
            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(controller.GetCustomAttribute<DonorRoleAccessAttribute>());
            Assert.Equal(4, actions.Length);
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>()));
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
            Assert.All(actions, method => Assert.Empty(method.GetParameters()));
        }

        /// <summary>Each action has its own role and its action name.</summary>
        /// <param name="action">The action.</param>
        /// <param name="role">The only role allowed.</param>
        [Theory]
        [InlineData(nameof(DashboardController.GetDonorDashboard), DonorRole.Donor)]
        [InlineData(nameof(DashboardController.GetAdminDashboard), DonorRole.Admin)]
        [InlineData(nameof(DashboardController.GetSuperAdminDashboard), DonorRole.SuperAdmin)]
        [InlineData(nameof(DashboardController.GetNotifications), DonorRole.Donor)]
        public void Actions_HaveTheirRoleAndName(string action, DonorRole role)
        {
            var roles = Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(DashboardController), action)).Roles;
            string name = Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DashboardController), action)).Name;

            Assert.Equal([role], roles);
            Assert.Equal(action, name);
        }

        /// <summary>Every action calls its service method and answers its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            IActionResult[] results = [await Controller().GetDonorDashboard(), await Controller().GetAdminDashboard(), await Controller().GetSuperAdminDashboard(), await Controller().GetNotifications()];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IDashboardService.GetDonorDashboardAsync), nameof(IDashboardService.GetAdminDashboardAsync), nameof(IDashboardService.GetSuperAdminDashboardAsync), nameof(IDashboardService.GetNotificationsAsync)], _service.Calls);
        }

        /// <summary>The service's data is answered unchanged in the envelope.</summary>
        [Fact]
        public async Task GetSuperAdminDashboard_AnswersTheServiceData()
        {
            var counters = new SuperAdminDashboardResult { OverallCount = 40, YearToDateCount = 6 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = counters };

            var body = Assert.IsType<ResultArgs>(Assert.IsType<ObjectResult>(await Controller().GetSuperAdminDashboard(), false).Value);

            Assert.Same(counters, body.ResultData);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, body.StatusMessage);
        }
    }
}
