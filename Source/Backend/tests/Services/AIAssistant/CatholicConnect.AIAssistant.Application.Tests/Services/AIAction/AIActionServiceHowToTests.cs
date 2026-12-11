namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIActionService.GetHowToOfferAsync"/>: the steps are offered only for a how-to question that names one catalog action AND only when the role holds the Read/Write right of its page (read fresh, never
    /// granted), without needing the actions setting; the in-chat form is offered only with the setting on and the portal API configured; a failed read or an incomplete token gives no offer.
    /// </summary>
    public class AIActionServiceHowToTests
    {
        private readonly FakeAIActionRepository _repository = new();
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionService> _logger = new();
        private static readonly AIPortalApiSetting _reachable = new() { DioceseBaseUrl = "https://diocese.test", ParishBaseUrl = "https://parish.test" };

        private AIActionService Service(UserContextData? user = null, AIChatSetting? setting = null, AIPortalApiSetting? portal = null)
        {
            return new AIActionService(_repository, _chat, _portal, user ?? ChatTestData.DioceseUser(), Options.Create(setting ?? new AIChatSetting()), Options.Create(portal ?? new AIPortalApiSetting()), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero)), _logger);
        }

        /// <summary>A role with the right gets the action of the question; the right is read once, for the page of the action, with the scope of the token; the actions setting is not needed for the steps.</summary>
        [Fact]
        public async Task GetHowToOffer_RoleMayWrite_ReturnsTheTarget()
        {
            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Vicariate];

            var offer = await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?");

            Assert.NotNull(offer);
            Assert.Equal("AddVicariate", offer.Target.Action.Code);
            Assert.False(offer.FormAvailable);
            var read = Assert.Single(_repository.RightsRequests);
            Assert.Equal((AIChatLimits.DiocesePortal, ChatTestData.DioceseId, AIActionFeatureIds.Diocese.Vicariate.ToString(CultureInfo.InvariantCulture)), (read.PortalCode, read.DioceseId, read.FeatureIds));
        }

        /// <summary>The in-chat form is offered only with the setting on and the portal API address configured.</summary>
        [Fact]
        public async Task GetHowToOffer_FormAvailable_NeedsTheSettingAndThePortalAddress()
        {
            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Vicariate];
            var on = new AIChatSetting { ActionsEnabled = true };

            Assert.True((await Service(setting: on, portal: _reachable).GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"))!.FormAvailable);
            Assert.False((await Service(setting: on).GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"))!.FormAvailable);
            Assert.False((await Service(setting: new AIChatSetting { ActionsEnabled = false }, portal: _reachable).GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"))!.FormAvailable);
        }

        /// <summary>A role without the Read/Write right of the page is never given the steps, and a message that is not a how-to question (or names no single action) reads no right at all.</summary>
        [Fact]
        public async Task GetHowToOffer_NoRightOrNoHowTo_ReturnsNull()
        {
            _repository.WritableFeatures = [];
            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"));
            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "Como agrego un vicariato"));
            Assert.Equal(2, _repository.RightsRequests.Count);

            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Vicariate];
            _repository.RightsRequests.Clear();
            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How many vicariates are there?"));
            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I delete a vicariate?"));
            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add an announcement and a vicariate?"));
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>Another page's right does not grant: a role that may write announcements only gets nothing for a vicariate.</summary>
        [Fact]
        public async Task GetHowToOffer_RightOfAnotherPage_DoesNotGrant()
        {
            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Announcements];

            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"));
            Assert.Equal("CreateAnnouncement", (await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add an announcement?"))?.Target.Action.Code);
        }

        /// <summary>A failed rights read, an incomplete token and a user with no role give no offer.</summary>
        [Fact]
        public async Task GetHowToOffer_FailedReadOrIncompleteToken_ReturnsNull()
        {
            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Vicariate];
            var noRole = new UserContextData { UserId = 32, DioceseId = ChatTestData.DioceseId, RoleId = 0, Portal = AIChatLimits.DiocesePortal };

            Assert.Null(await Service(noRole).GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"));
            Assert.Empty(_repository.RightsRequests);

            _repository.RightsThrow = true;
            Assert.Null(await Service().GetHowToOfferAsync(AIChatLimits.DiocesePortal, "How do I add a vicariate?"));
        }
    }
}
