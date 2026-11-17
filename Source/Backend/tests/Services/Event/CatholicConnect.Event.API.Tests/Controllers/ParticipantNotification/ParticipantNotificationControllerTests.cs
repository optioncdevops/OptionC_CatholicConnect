namespace CatholicConnect.Event.API.Tests.Controllers.ParticipantNotification
{
    /// <summary>
    /// Tests for <see cref="ParticipantNotificationController"/>: the class accepts only the participant token (the Participant scheme, never a staff token), each
    /// action has its verb, calls its service method once with the bound arguments and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ParticipantNotificationControllerTests
    {
        private readonly FakeParticipantNotificationService _service = new();

        private ParticipantNotificationController Controller()
        {
            return new ParticipantNotificationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresTheParticipantTokenOnly()
        {
            var authorize = typeof(ParticipantNotificationController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Equal(ParticipantAuthentication.Scheme, authorize.AuthenticationSchemes);
            Assert.Null(typeof(ParticipantNotificationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(ParticipantNotificationController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantNotificationController), nameof(ParticipantNotificationController.GetNotifications)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantNotificationController), nameof(ParticipantNotificationController.GetNotificationSummary)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ParticipantNotificationController), nameof(ParticipantNotificationController.MarkNotificationRead)));
        }

        [Fact]
        public void Actions_AreNeverAnonymous()
        {
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantNotificationController), nameof(ParticipantNotificationController.GetNotifications)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantNotificationController), nameof(ParticipantNotificationController.GetNotificationSummary)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParticipantNotificationController), nameof(ParticipantNotificationController.MarkNotificationRead)));
        }

        [Fact]
        public void Query_CarriesNoParticipant()
        {
            string[] names = [.. typeof(ParticipantPageQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParticipantId", names);
        }

        [Fact]
        public async Task GetNotifications_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParticipantPageQueryDTO();

            var result = await Controller().GetNotifications(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantNotificationService.GetNotificationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetNotifications_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetNotifications(new ParticipantPageQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetNotificationSummary_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetNotificationSummary();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantNotificationService.GetNotificationSummaryAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetNotificationSummary_ServiceAnswersInternalServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetNotificationSummary();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task MarkNotificationRead_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().MarkNotificationRead(9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantNotificationService.MarkNotificationReadAsync)], _service.Calls);
            Assert.Equal(9, _service.LastId);
        }

        [Fact]
        public async Task MarkNotificationRead_NotificationNotTheParticipants_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().MarkNotificationRead(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
