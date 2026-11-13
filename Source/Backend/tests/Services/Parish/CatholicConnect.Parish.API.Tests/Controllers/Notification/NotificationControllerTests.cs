namespace CatholicConnect.Parish.API.Tests.Controllers.Notification
{
    /// <summary>
    /// Tests for <see cref="NotificationController"/>: the class is protected by the token and has no menu feature (any signed-in user has notifications), the
    /// mark-read body is JSON, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class NotificationControllerTests
    {
        private readonly FakeNotificationService _service = new();

        private NotificationController Controller()
        {
            return new NotificationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndNoFeature()
        {
            Assert.NotNull(typeof(NotificationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(NotificationController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NotificationController), nameof(NotificationController.GetNotifications)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NotificationController), nameof(NotificationController.GetNotificationSummary)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(NotificationController), nameof(NotificationController.MarkNotificationRead)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(NotificationController), nameof(NotificationController.MarkAllNotificationsRead)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(NotificationController), nameof(NotificationController.DeleteNotification)));
        }

        [Fact]
        public void MarkNotificationRead_ReadsItsBodyAsJson()
        {
            var parameter = typeof(NotificationController).GetMethod(nameof(NotificationController.MarkNotificationRead))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetNotifications_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new NotificationQueryDTO { UnreadOnly = true };

            var result = await Controller().GetNotifications(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INotificationService.GetNotificationsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetNotificationSummary_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetNotificationSummary();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INotificationService.GetSummaryAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetNotificationSummary_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetNotificationSummary();

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task MarkNotificationRead_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new NotificationIdDTO { Id = 4 };

            var result = await Controller().MarkNotificationRead(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INotificationService.MarkReadAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task MarkNotificationRead_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().MarkNotificationRead(new NotificationIdDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task MarkAllNotificationsRead_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().MarkAllNotificationsRead();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INotificationService.MarkAllReadAsync)], _service.Calls);
        }

        [Fact]
        public async Task DeleteNotification_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteNotification(9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INotificationService.DeleteAsync)], _service.Calls);
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteNotification_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteNotification(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
