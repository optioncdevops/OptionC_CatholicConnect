namespace CatholicConnect.Parish.API.Tests.Controllers.SacramentApplication
{
    /// <summary>
    /// Tests for <see cref="SacramentApplicationController"/>: the class is protected by the token and the New Registrations feature (3) with no action-level
    /// feature, the list is a GET bound from the query string, the decisions are PUTs bound from the body, each action calls its service method once with the request
    /// value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SacramentApplicationControllerTests
    {
        private readonly FakeSacramentApplicationService _service = new();

        private SacramentApplicationController Controller()
        {
            return new SacramentApplicationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheNewRegistrationsFeature()
        {
            Assert.NotNull(typeof(SacramentApplicationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(SacramentApplicationController).GetCustomAttribute<AllowAnonymousAttribute>());
            var access = typeof(SacramentApplicationController).GetCustomAttribute<FeatureAccessAttribute>()!;
            Assert.Equal(ParishFeature.NewRegistrations, access.Feature);
            Assert.False(access.ReadIsEnough);
        }

        [Theory]
        [InlineData(nameof(SacramentApplicationController.GetSacramentApplications))]
        [InlineData(nameof(SacramentApplicationController.ApproveSacramentApplication))]
        [InlineData(nameof(SacramentApplicationController.RejectSacramentApplication))]
        public void Actions_UseTheClassFeature(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SacramentApplicationController), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SacramentApplicationController), nameof(SacramentApplicationController.GetSacramentApplications)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SacramentApplicationController), nameof(SacramentApplicationController.ApproveSacramentApplication)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SacramentApplicationController), nameof(SacramentApplicationController.RejectSacramentApplication)));
            Assert.NotNull(typeof(SacramentApplicationController).GetMethod(nameof(SacramentApplicationController.GetSacramentApplications))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(SacramentApplicationController).GetMethod(nameof(SacramentApplicationController.ApproveSacramentApplication))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(SacramentApplicationController).GetMethod(nameof(SacramentApplicationController.RejectSacramentApplication))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetSacramentApplications_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentApplicationQueryDTO { Kind = 1, Status = 1 };

            var result = await Controller().GetSacramentApplications(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentApplicationService.GetApplicationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task ApproveSacramentApplication_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SacramentApplicationDecisionDTO { Id = 4, Note = "Sunday." };

            var result = await Controller().ApproveSacramentApplication(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentApplicationService.ApproveAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ApproveSacramentApplication_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.SacramentApplicationReceived };

            var result = await Controller().ApproveSacramentApplication(new SacramentApplicationDecisionDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RejectSacramentApplication_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new SacramentApplicationRejectDTO { Id = 4, Note = "No." };

            var result = await Controller().RejectSacramentApplication(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentApplicationService.RejectAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
