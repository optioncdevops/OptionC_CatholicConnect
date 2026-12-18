namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of DashboardController: the real FeatureAccessFilter and AuthenticationService run against the attributes of
    /// the real actions. The Dashboard feature (1) is checked: Read Only reads, a right on another feature only is refused, no user is refused.
    /// </summary>
    public class DashboardAccessTests
    {
        /// <summary>Runs the real feature filter for an action with a user holding one right on one feature.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(DashboardController);
            object[] metadata = [.. controller.GetCustomAttributes(true), .. controller.GetMethod(action)!.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Read Only on the Dashboard runs both actions, and that feature is the one checked.</summary>
        /// <param name="action">The action.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(DashboardController.GetDashboard))]
        [InlineData(nameof(DashboardController.GetDashboardBanner))]
        [InlineData(nameof(DashboardController.GetParishClock))]
        public async Task ReadOnlyOnTheDashboard_RunsAndChecksTheFeature(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.Dashboard, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.Dashboard, checkedFeature);
        }

        /// <summary>A right on the General Settings only (the banners' own page) is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RightOnTheGeneralSettingsOnly_Gets403()
        {
            var (ran, refusal, _) = await Run(nameof(DashboardController.GetDashboardBanner), ParishFeature.GeneralSettings, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>No user is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Gets401()
        {
            var (ran, refusal, _) = await Run(nameof(DashboardController.GetDashboard), ParishFeature.Dashboard, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }
    }
}
