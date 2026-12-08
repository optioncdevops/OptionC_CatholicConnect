namespace CatholicConnect.JobPortal.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Hand-written fake of IDashboardService: every method answers with the same configured ResultArgs and records its name.
    /// </summary>
    public sealed class FakeDashboardService: IDashboardService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetPosterDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPosterDashboardAsync()
        {
            Calls.Add(nameof(GetPosterDashboardAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSeekerDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSeekerDashboardAsync()
        {
            Calls.Add(nameof(GetSeekerDashboardAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="DashboardController"/> (PHASE.md section 3, U9-01): the class needs a token; GetPosterDashboard carries the poster filter and
    /// GetSeekerDashboard the seeker filter; verbs and catalog names; each action calls its service method once and the status becomes the HTTP answer.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndEachActionItsRole()
        {
            Assert.NotNull(typeof(DashboardController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Single(ActionResults.AttributesOf<PosterAccessAttribute>(typeof(DashboardController), nameof(DashboardController.GetPosterDashboard)));
            Assert.Empty(ActionResults.AttributesOf<SeekerAccessAttribute>(typeof(DashboardController), nameof(DashboardController.GetPosterDashboard)));
            Assert.Single(ActionResults.AttributesOf<SeekerAccessAttribute>(typeof(DashboardController), nameof(DashboardController.GetSeekerDashboard)));
            Assert.Empty(ActionResults.AttributesOf<PosterAccessAttribute>(typeof(DashboardController), nameof(DashboardController.GetSeekerDashboard)));
        }

        [Theory]
        [InlineData(nameof(DashboardController.GetPosterDashboard), DashboardActionName.GetPosterDashboard)]
        [InlineData(nameof(DashboardController.GetSeekerDashboard), DashboardActionName.GetSeekerDashboard)]
        public void Action_IsAGetWithItsName(string action, string name)
        {
            Assert.Equal("GET", Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(DashboardController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DashboardController), action)).Name);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_Return200()
        {
            var controller = new DashboardController(_service);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetPosterDashboard()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetSeekerDashboard()));
            Assert.Equal(["GetPosterDashboardAsync", "GetSeekerDashboardAsync"], _service.Calls);
        }

        [Fact]
        public async Task Actions_ServiceForbids_Return403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = JobPortalMessages.SeekerOnly };
            var controller = new DashboardController(_service);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(await controller.GetPosterDashboard()));
            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(await controller.GetSeekerDashboard()));
        }
    }
}
