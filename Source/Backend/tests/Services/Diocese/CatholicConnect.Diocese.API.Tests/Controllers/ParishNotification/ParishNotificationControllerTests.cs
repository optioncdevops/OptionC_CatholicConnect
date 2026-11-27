namespace CatholicConnect.Diocese.API.Tests.Controllers.ParishNotification
{
    /// <summary>
    /// Tests for <see cref="ParishNotificationController"/>: token and the Notification feature right required, each action has its verb, calls its service method once with the bound value
    /// and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ParishNotificationControllerTests
    {
        private readonly FakeParishNotificationService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheNotificationFeature()
        {
            Assert.NotNull(typeof(ParishNotificationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Notification, typeof(ParishNotificationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(51, (int)DioceseFeature.Notification);
        }

        [Theory]
        [InlineData(nameof(ParishNotificationController.GetParishNotifications), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishNotificationController.GetParishNotification), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishNotificationController.GetParishNotificationOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishNotificationController.SaveParishNotification), typeof(HttpPostAttribute))]
        [InlineData(nameof(ParishNotificationController.CancelParishNotification), typeof(HttpPutAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(ParishNotificationController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheFiveParishNotificationActions()
        {
            string[] actions = [.. typeof(ParishNotificationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(ParishNotificationController.CancelParishNotification), nameof(ParishNotificationController.GetParishNotification), nameof(ParishNotificationController.GetParishNotificationOptions), nameof(ParishNotificationController.GetParishNotifications), nameof(ParishNotificationController.SaveParishNotification)], actions.Order());
        }

        [Fact]
        public async Task GetParishNotifications_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParishNotificationQueryDTO { PageNumber = 2, Search = "Lent" };

            var result = await new ParishNotificationController(_service).GetParishNotifications(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishNotificationService.GetParishNotificationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishNotifications_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await new ParishNotificationController(_service).GetParishNotifications(new ParishNotificationQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetParishNotification_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new ParishNotificationController(_service).GetParishNotification(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishNotificationService.GetParishNotificationByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishNotification_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new ParishNotificationController(_service).GetParishNotification(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetParishNotificationOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new ParishNotificationController(_service).GetParishNotificationOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishNotificationService.GetParishNotificationOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveParishNotification_ServiceAnswersCreated_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new ParishNotificationDTO { Title = "Lent", Content = "Text.", ToAdministrators = true, Scope = ParishNotificationScope.EveryParish };

            var result = await new ParishNotificationController(_service).SaveParishNotification(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishNotificationService.AddParishNotificationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveParishNotification_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.ParishNotificationNoRecipient };

            var result = await new ParishNotificationController(_service).SaveParishNotification(new ParishNotificationDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CancelParishNotification_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ParishNotificationCancelDTO { Id = 5 };

            var result = await new ParishNotificationController(_service).CancelParishNotification(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishNotificationService.CancelParishNotificationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task CancelParishNotification_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new ParishNotificationController(_service).CancelParishNotification(new ParishNotificationCancelDTO { Id = 5 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
