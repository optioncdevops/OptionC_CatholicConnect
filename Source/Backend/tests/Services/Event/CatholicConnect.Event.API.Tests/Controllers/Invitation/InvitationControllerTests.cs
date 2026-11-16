namespace CatholicConnect.Event.API.Tests.Controllers.Invitation
{
    /// <summary>
    /// Tests for <see cref="InvitationController"/>: the class needs a token and the Events right, each action has its verb, calls its service method once with the
    /// bound arguments and maps the status of the ResultArgs to the HTTP answer; the DTO carries no parish, audit field or sender.
    /// </summary>
    public class InvitationControllerTests
    {
        private readonly FakeInvitationService _service = new();

        private InvitationController Controller()
        {
            return new InvitationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEventsRight()
        {
            Assert.NotNull(typeof(InvitationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(InvitationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Events, typeof(InvitationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InvitationController), nameof(InvitationController.GetInvitations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InvitationController), nameof(InvitationController.GetShareLinks)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(InvitationController), nameof(InvitationController.SendInvitation)));
        }

        [Fact]
        public void Dto_CarriesNoParishAndNoAuditField()
        {
            string[] names = [.. typeof(InvitationDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("EventId", names);
        }

        [Fact]
        public async Task GetInvitations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetInvitations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInvitationService.GetInvitationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetShareLinks_MapsTheStatusAndPassesTheEvent(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetShareLinks(3);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInvitationService.GetShareLinksAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SendInvitation_MapsTheStatusAndPassesTheBody(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.InvitationNotSent };
            var input = new InvitationDTO { Subject = "Come" };

            var result = await Controller().SendInvitation(3, input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInvitationService.SendInvitationAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
