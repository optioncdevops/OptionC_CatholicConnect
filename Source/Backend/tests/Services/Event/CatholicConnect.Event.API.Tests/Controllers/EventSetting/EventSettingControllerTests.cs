namespace CatholicConnect.Event.API.Tests.Controllers.EventSetting
{
    /// <summary>
    /// Tests for <see cref="EventSettingController"/>: the class needs a token and the Event Settings right, each action has its verb, calls its service
    /// method once with the bound arguments and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class EventSettingControllerTests
    {
        private readonly FakeEventSettingService _service = new();

        private EventSettingController Controller()
        {
            return new EventSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEventSettingsRight()
        {
            Assert.NotNull(typeof(EventSettingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(EventSettingController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.EventSettings, typeof(EventSettingController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventSettingController), nameof(EventSettingController.GetEventSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EventSettingController), nameof(EventSettingController.UpdateEventSetting)));
        }

        [Fact]
        public async Task GetEventSetting_ServiceSucceeds_ReturnsOkAndPassesTheEventId()
        {
            var result = await Controller().GetEventSetting(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventSettingService.GetEventSettingAsync)], _service.Calls);
            Assert.Equal(4, _service.LastEventId);
        }

        [Fact]
        public async Task GetEventSetting_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEventSetting(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateEventSetting_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new EventSettingDTO { DiscountsEnabled = true };

            var result = await Controller().UpdateEventSetting(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventSettingService.UpdateEventSettingAsync)], _service.Calls);
            Assert.Equal(4, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateEventSetting_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventSettingsLocked };

            var result = await Controller().UpdateEventSetting(4, new EventSettingDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
