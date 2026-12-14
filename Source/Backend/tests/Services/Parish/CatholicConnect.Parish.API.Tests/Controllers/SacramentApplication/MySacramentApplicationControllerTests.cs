namespace CatholicConnect.Parish.API.Tests.Controllers.SacramentApplication
{
    /// <summary>
    /// Tests for <see cref="MySacramentApplicationController"/>: the class is protected by the token and the Sacrament Applications feature (312) with no
    /// action-level feature (the add needs Read/Write), the reads are GETs, the add is a POST bound from the body, each action calls its service method once and maps
    /// the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MySacramentApplicationControllerTests
    {
        private readonly FakeSacramentApplicationService _service = new();

        private MySacramentApplicationController Controller()
        {
            return new MySacramentApplicationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheSacramentApplicationsFeature()
        {
            Assert.NotNull(typeof(MySacramentApplicationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(MySacramentApplicationController).GetCustomAttribute<AllowAnonymousAttribute>());
            var access = typeof(MySacramentApplicationController).GetCustomAttribute<FeatureAccessAttribute>()!;
            Assert.Equal(ParishFeature.SacramentApplications, access.Feature);
            Assert.Equal(312, (int)access.Feature);
            Assert.False(access.ReadIsEnough);
        }

        [Theory]
        [InlineData(nameof(MySacramentApplicationController.GetMySacramentApplications))]
        [InlineData(nameof(MySacramentApplicationController.GetMySacramentApplicationOptions))]
        [InlineData(nameof(MySacramentApplicationController.AddMySacramentApplication))]
        public void Actions_UseTheClassFeature(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MySacramentApplicationController), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MySacramentApplicationController), nameof(MySacramentApplicationController.GetMySacramentApplications)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MySacramentApplicationController), nameof(MySacramentApplicationController.GetMySacramentApplicationOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MySacramentApplicationController), nameof(MySacramentApplicationController.AddMySacramentApplication)));
            Assert.NotNull(typeof(MySacramentApplicationController).GetMethod(nameof(MySacramentApplicationController.GetMySacramentApplications))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.Empty(typeof(MySacramentApplicationController).GetMethod(nameof(MySacramentApplicationController.GetMySacramentApplicationOptions))!.GetParameters());
            Assert.NotNull(typeof(MySacramentApplicationController).GetMethod(nameof(MySacramentApplicationController.AddMySacramentApplication))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetMySacramentApplications_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentApplicationQueryDTO { Status = 2 };

            var result = await Controller().GetMySacramentApplications(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentApplicationService.GetMyApplicationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMySacramentApplicationOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMySacramentApplicationOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentApplicationService.GetMyOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task AddMySacramentApplication_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.SacramentApplicationSent, ResultData = 9 };
            var input = new SacramentApplicationDTO { MemberId = 3, Kind = 1 };

            var result = await Controller().AddMySacramentApplication(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentApplicationService.AddApplicationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task AddMySacramentApplication_ServiceRefuses_ReturnsItsStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ParishMessages.SacramentApplicationNotHead };

            var result = await Controller().AddMySacramentApplication(new SacramentApplicationDTO { MemberId = 3, Kind = 2 });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }
    }
}
