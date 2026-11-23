namespace CatholicConnect.Diocese.API.Tests.Controllers.MinistryOverview
{
    /// <summary>
    /// Tests for <see cref="MinistryOverviewController"/>: a token and feature 50 (Ministries) are required, the one action is a GET that passes the
    /// query to the service and maps the status of the ResultArgs.
    /// </summary>
    public class MinistryOverviewControllerTests
    {
        private readonly FakeMinistryService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheMinistriesFeature()
        {
            Assert.NotNull(typeof(MinistryOverviewController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Ministries, typeof(MinistryOverviewController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(50, (int)DioceseFeature.Ministries);
        }

        [Fact]
        public void GetMinistryOverview_IsAGet()
        {
            Assert.NotNull(typeof(MinistryOverviewController).GetMethod(nameof(MinistryOverviewController.GetMinistryOverview))!.GetCustomAttribute<HttpGetAttribute>());
        }

        [Fact]
        public async Task GetMinistryOverview_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MinistryOverviewQueryDTO { Kind = 2 };

            var result = await new MinistryOverviewController(_service).GetMinistryOverview(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.GetAllMinistryListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMinistryOverview_ServiceRefuses_ReturnsItsStatus()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await new MinistryOverviewController(_service).GetMinistryOverview(new MinistryOverviewQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }
    }
}
