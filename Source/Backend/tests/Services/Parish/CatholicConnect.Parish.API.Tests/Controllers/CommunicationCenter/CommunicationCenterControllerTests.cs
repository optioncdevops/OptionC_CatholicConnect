namespace CatholicConnect.Parish.API.Tests.Controllers.CommunicationCenter
{
    /// <summary>
    /// Tests for <see cref="CommunicationCenterController"/>: the class is protected by the token and has no menu feature, each action carries its verb, calls its
    /// service method once with the request value (and the right prayer list action) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CommunicationCenterControllerTests
    {
        private readonly FakeCommunicationCenterService _service = new();

        private CommunicationCenterController Controller()
        {
            return new CommunicationCenterController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndNoFeature()
        {
            Assert.NotNull(typeof(CommunicationCenterController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(CommunicationCenterController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            var type = typeof(CommunicationCenterController);
            foreach (string name in new[] { nameof(CommunicationCenterController.GetCommunicationPreferences), nameof(CommunicationCenterController.GetPrayerWall), nameof(CommunicationCenterController.GetMyPrayerRequests), nameof(CommunicationCenterController.GetClergyPrayerRequests), nameof(CommunicationCenterController.GetConversations), nameof(CommunicationCenterController.GetConversationMessages), nameof(CommunicationCenterController.GetNewsletterSubscriptions) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, name));
            }

            foreach (string name in new[] { nameof(CommunicationCenterController.SavePrayerRequest), nameof(CommunicationCenterController.StartConversation), nameof(CommunicationCenterController.ReplyConversation) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, name));
            }

            foreach (string name in new[] { nameof(CommunicationCenterController.SaveCommunicationPreferences), nameof(CommunicationCenterController.TogglePrayerRequestPrayed), nameof(CommunicationCenterController.MarkConversationRead), nameof(CommunicationCenterController.SaveNewsletterSubscription), nameof(CommunicationCenterController.UnsubscribeAllNewsletters) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, name));
            }
        }

        [Fact]
        public async Task GetCommunicationPreferences_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetCommunicationPreferences();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunicationCenterService.GetPreferencesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetPrayerWall_PassesActionThreeAndTheQuery()
        {
            var query = new CommunicationQueryDTO();

            var result = await Controller().GetPrayerWall(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(DefaultNumber.Three, _service.LastAction);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMyPrayerRequests_PassesActionFour()
        {
            await Controller().GetMyPrayerRequests(new CommunicationQueryDTO());

            Assert.Equal(DefaultNumber.Four, _service.LastAction);
        }

        [Fact]
        public async Task GetClergyPrayerRequests_Forbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().GetClergyPrayerRequests(new CommunicationQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal(DefaultNumber.Five, _service.LastAction);
        }

        [Fact]
        public async Task SavePrayerRequest_Created_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new PrayerRequestDTO { Category = "Healing", Intention = "For my mother" };

            var result = await Controller().SavePrayerRequest(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunicationCenterService.AddPrayerRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ReplyConversation_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ReplyConversation(new ConversationReplyDTO { Id = 4, Body = "Hi" });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveCommunicationPreferences_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CommunicationPreferenceDTO { EmailOn = true };

            var result = await Controller().SaveCommunicationPreferences(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunicationCenterService.SavePreferencesAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UnsubscribeAllNewsletters_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().UnsubscribeAllNewsletters();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunicationCenterService.UnsubscribeAllNewslettersAsync)], _service.Calls);
        }
    }
}
