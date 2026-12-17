namespace CatholicConnect.Parish.API.Tests.Controllers.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardController"/>: the class is protected by the token and the Dashboard feature (1), both actions are GETs that carry no parish,
    /// call their service method once and map the status of the ResultArgs to the HTTP answer; the banner answers the image itself on success.
    /// </summary>
    public class DashboardControllerTests
    {
        private readonly FakeDashboardService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DashboardController Create()
        {
            return new DashboardController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Dashboard feature; the two actions are GETs, not anonymous, with no action-level right.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheDashboardFeature()
        {
            var controller = typeof(DashboardController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.Dashboard, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(1, (int)ParishFeature.Dashboard);
            Assert.Equal([nameof(DashboardController.GetDashboard), nameof(DashboardController.GetDashboardBanner), nameof(DashboardController.GetParishClock)], actions);
            foreach (string action in actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }

            Assert.Empty(controller.GetMethod(nameof(DashboardController.GetDashboard))!.GetParameters());
            Assert.NotNull(controller.GetMethod(nameof(DashboardController.GetDashboardBanner))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>GetDashboard calls the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboard_CallsTheService()
        {
            await Create().GetDashboard();

            Assert.Equal([nameof(IDashboardService.GetDashboardAsync)], _service.Calls);
        }

        /// <summary>The clock action calls the service and answers its result.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParishClock_CallsTheService()
        {
            var result = await Create().GetParishClock();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDashboardService.GetParishClockAsync)], _service.Calls);
        }

        /// <summary>GetDashboard maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDashboard_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetDashboard();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>GetDashboardBanner passes the identifier and answers the image itself on success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardBanner_Success_AnswersTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x", ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await Create().GetDashboardBanner(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([1, 2], file.FileContents);
            Assert.Equal(7, _service.LastArgument);
            Assert.Equal([nameof(IDashboardService.GetBannerAsync)], _service.Calls);
        }

        /// <summary>GetDashboardBanner answers the envelope with the status when the service refuses.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDashboardBanner_Refused_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetDashboardBanner(7);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }

    /// <summary>
    /// Hand-written fake of IDashboardService: answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeDashboardService: IDashboardService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDashboardAsync()
        {
            Calls.Add(nameof(GetDashboardAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records the call.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishClockAsync()
        {
            Calls.Add(nameof(GetParishClockAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetBannerAsync.</summary>
        /// <param name="bannerId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBannerAsync(int bannerId)
        {
            Calls.Add(nameof(GetBannerAsync));
            LastArgument = bannerId;
            return Task.FromResult(Answer);
        }
    }
}
