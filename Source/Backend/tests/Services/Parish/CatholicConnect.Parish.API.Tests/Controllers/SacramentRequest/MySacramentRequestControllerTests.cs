namespace CatholicConnect.Parish.API.Tests.Controllers.SacramentRequest
{
    /// <summary>
    /// Tests for <see cref="MySacramentRequestController"/>: the class needs a token but no menu feature (the rows are the caller's own, decision P60), the action is
    /// a GET bound from the query string, calls its service method once with the query and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MySacramentRequestControllerTests
    {
        private readonly FakeSacramentRequestService _service = new();

        private MySacramentRequestController Controller()
        {
            return new MySacramentRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenButNoFeature()
        {
            Assert.NotNull(typeof(MySacramentRequestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(MySacramentRequestController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(MySacramentRequestController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MySacramentRequestController), nameof(MySacramentRequestController.GetMySacramentRequests)));
        }

        [Fact]
        public void GetMySacramentRequests_IsAGetBoundFromTheQueryString()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MySacramentRequestController), nameof(MySacramentRequestController.GetMySacramentRequests)));
            var parameter = typeof(MySacramentRequestController).GetMethod(nameof(MySacramentRequestController.GetMySacramentRequests))!.GetParameters().Single();
            Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public async Task GetMySacramentRequests_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentRequestQueryDTO { Status = 2 };

            var result = await Controller().GetMySacramentRequests(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentRequestService.GetMyRequestsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMySacramentRequests_ServiceAnswersUnauthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetMySacramentRequests(new SacramentRequestQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }
    }
}
