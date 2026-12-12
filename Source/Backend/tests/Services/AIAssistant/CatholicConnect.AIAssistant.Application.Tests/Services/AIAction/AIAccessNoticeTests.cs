namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the access notice: <see cref="AIAccessNotice"/> (which messages ask for a change on a catalog page, and the text) and <see cref="AIActionService.GetAccessNoticeAsync"/> (the rights read decides; the notice and the
    /// offer use the same read; a failed read or an incomplete token gives no notice and never blocks the chat).
    /// </summary>
    public class AIAccessNoticeTests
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

        // ---- reading the message ----

        /// <summary>A change word with a noun of the catalog finds the action; the same page is returned once.</summary>
        [Theory]
        [InlineData("Add a new announcement", "CreateAnnouncement")]
        [InlineData("please create the vicariate Saint Paul", "AddVicariate")]
        [InlineData("I want to edit a deanery", "AddVicariate")]
        [InlineData("add two members to the commission", "CreateCommission")]
        [InlineData("Crear un anuncio para la Navidad", "CreateAnnouncement")]
        [InlineData("añadir una comisión", "CreateCommission")]
        public void FindRequestedActions_ChangeWordAndNoun_FindsThePage(string message, string expectedFirstCode)
        {
            var found = AIAccessNotice.FindRequestedActions(AIChatLimits.DiocesePortal, message);

            Assert.Equal(expectedFirstCode, found[0].Code);
            Assert.Equal(found.Count, found.Select(action => action.FeatureId).Distinct().Count());
        }

        /// <summary>A question or a read request with no change word is never judged, and a message with no catalog noun is not either.</summary>
        [Theory]
        [InlineData("Show me the announcements")]
        [InlineData("What is new in the diocese?")]
        [InlineData("Who created the commission?")]
        [InlineData("Add a family")]
        [InlineData("")]
        public void FindRequestedActions_NoChangeWordOrNoNoun_FindsNothing(string message)
        {
            Assert.Empty(AIAccessNotice.FindRequestedActions(AIChatLimits.DiocesePortal, message));
        }

        /// <summary>Only the actions of the portal of the token are looked for: a vicariate is not a Parish page.</summary>
        [Fact]
        public void FindRequestedActions_OtherPortal_FindsOnlyThatPortalsActions()
        {
            Assert.Empty(AIAccessNotice.FindRequestedActions(AIChatLimits.ParishPortal, "add a vicariate"));
            Assert.Single(AIAccessNotice.FindRequestedActions(AIChatLimits.ParishPortal, "add an announcement"));
            Assert.Empty(AIAccessNotice.FindRequestedActions("event", "add an announcement"));
        }

        /// <summary>The text names the page and the person to ask, in English and in Spanish, with no placeholder left.</summary>
        [Fact]
        public void BuildText_NamesThePageAndWhomToAsk()
        {
            var denied = AIAccessNotice.FindRequestedActions(AIChatLimits.DiocesePortal, "add an announcement and a vicariate");

            string english = AIAccessNotice.BuildText(AIChatLimits.DiocesePortal, "en", denied);
            string spanish = AIAccessNotice.BuildText(AIChatLimits.ParishPortal, "es", denied);

            Assert.Contains("\"Announcements\"", english, StringComparison.Ordinal);
            Assert.Contains("\"Vicariate\"", english, StringComparison.Ordinal);
            Assert.Contains("Diocese administrator", english, StringComparison.Ordinal);
            Assert.Contains("administrador de la parroquia", spanish, StringComparison.Ordinal);
            Assert.DoesNotContain("{", english + spanish, StringComparison.Ordinal);
        }

        // ---- the rights decide ----

        /// <summary>A role with no write right on the page gets the notice, and only that page is read (the same read as the offer, with the token's scope).</summary>
        [Fact]
        public async Task GetAccessNotice_NoWriteRight_GivesTheNoticeForThatPage()
        {
            _repository.WritableFeatures = [];

            string? notice = await Service().GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "Create an announcement", "en");

            Assert.NotNull(notice);
            Assert.Contains("\"Announcements\"", notice, StringComparison.Ordinal);
            var request = Assert.Single(_repository.RightsRequests);
            Assert.Equal((AIChatLimits.DiocesePortal, ChatTestData.DioceseId, 32, 2, "5"), (request.PortalCode, request.DioceseId, request.UserId, request.RoleId, request.FeatureIds));
        }

        /// <summary>A role that may write the page gets no notice; a role that may write one of two requested pages gets the notice for the other only.</summary>
        [Fact]
        public async Task GetAccessNotice_WriteRight_GivesNoNoticeForThatPage()
        {
            _repository.WritableFeatures = [5];
            Assert.Null(await Service().GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "Create an announcement", "en"));

            string? notice = await Service().GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "Create an announcement and a vicariate", "en");

            Assert.NotNull(notice);
            Assert.Contains("\"Vicariate\"", notice, StringComparison.Ordinal);
            Assert.DoesNotContain("\"Announcements\"", notice, StringComparison.Ordinal);
        }

        /// <summary>A message that asks for no change reads no rights at all (no database call on an ordinary question).</summary>
        [Fact]
        public async Task GetAccessNotice_OrdinaryQuestion_ReadsNothing()
        {
            Assert.Null(await Service().GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "How many parishes are there?", "en"));

            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>The notice does not depend on the actions setting: with ActionsEnabled off it is still given.</summary>
        [Fact]
        public async Task GetAccessNotice_ActionsSettingOff_StillGivesTheNotice()
        {
            _repository.WritableFeatures = [];

            Assert.NotNull(await Service(setting: new AIChatSetting { ActionsEnabled = false }).GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "add a vicariate", "en"));
        }

        /// <summary>The Parish portal uses its parish and its own page.</summary>
        [Fact]
        public async Task GetAccessNotice_ParishPortal_UsesTheParishScope()
        {
            _repository.WritableFeatures = [];

            string? notice = await Service(ChatTestData.ParishUser()).GetAccessNoticeAsync(AIChatLimits.ParishPortal, "post an announcement", "en");

            Assert.Contains("Parish administrator", notice, StringComparison.Ordinal);
            var request = Assert.Single(_repository.RightsRequests);
            Assert.Equal((ChatTestData.ParishId, "21"), (request.ParishId, request.FeatureIds));
        }

        /// <summary>A failed rights read and an incomplete token give no notice (the chat goes on; the portal API stays the final authority).</summary>
        [Fact]
        public async Task GetAccessNotice_ReadFailsOrTokenIncomplete_GivesNoNotice()
        {
            _repository.RightsThrow = true;
            Assert.Null(await Service().GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "add a vicariate", "en"));

            _repository.RightsThrow = false;
            _repository.RightsRequests.Clear();
            var noRole = new UserContextData { UserId = 32, DioceseId = 11, RoleId = 0, Portal = AIChatLimits.DiocesePortal };
            Assert.Null(await Service(noRole).GetAccessNoticeAsync(AIChatLimits.DiocesePortal, "add a vicariate", "en"));
            Assert.Empty(_repository.RightsRequests);
        }

        // ---- the form a short "add a new ..." request opens ----

        /// <summary>A short request to create something that has a form finds that action, whatever the wording or the language.</summary>
        [Theory]
        [InlineData("Add a new announcement", "CreateAnnouncement")]
        [InlineData("create announcement", "CreateAnnouncement")]
        [InlineData("I want to post an announcement", "CreateAnnouncement")]
        [InlineData("add vicariate", "AddVicariate")]
        [InlineData("Crear un anuncio", "CreateAnnouncement")]
        public void FindFormAction_ShortCreateRequest_FindsTheForm(string message, string expectedCode)
        {
            Assert.Equal(expectedCode, AIAccessNotice.FindFormAction(AIChatLimits.DiocesePortal, message)?.Code);
        }

        /// <summary>A question, an edit, a message with no catalog noun, a long message that may carry values, and an action with no form (people) never open a form with no model call.</summary>
        [Theory]
        [InlineData("How do I add an announcement?")]
        [InlineData("what is a new announcement")]
        [InlineData("Update the vicariate")]
        [InlineData("add a parish")]
        [InlineData("show me the announcements")]
        [InlineData("add a new announcement about the Christmas Masses for all parishes next week")]
        [InlineData("create a commission")]
        [InlineData("add an announcement and a vicariate")]
        [InlineData("")]
        public void FindFormAction_NotAShortCreateRequest_FindsNothing(string message)
        {
            Assert.Null(AIAccessNotice.FindFormAction(AIChatLimits.DiocesePortal, message));
        }

        /// <summary>The Parish portal finds its own forms only.</summary>
        [Fact]
        public void FindFormAction_ParishPortal_UsesItsOwnCatalog()
        {
            Assert.Equal("CreateAnnouncement", AIAccessNotice.FindFormAction(AIChatLimits.ParishPortal, "add a new announcement")?.Code);
            Assert.Null(AIAccessNotice.FindFormAction(AIChatLimits.ParishPortal, "add vicariate"));
        }

        /// <summary>A role with the right gets the form of the page; the rights are read once for that page.</summary>
        [Fact]
        public async Task GetFormOpen_RoleMayWrite_ReturnsTheForm()
        {
            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Announcements];

            var form = await Service(setting: new AIChatSetting { ActionsEnabled = true }, portal: _reachable).GetFormOpenAsync(AIChatLimits.DiocesePortal, "add a new announcement");

            Assert.Equal("CreateAnnouncement", form?.Code);
            Assert.Contains(form!.Fields, field => field.Name == "title" && field.Required);
            Assert.Single(_repository.RightsRequests);
        }

        /// <summary>No right, a message that asks for no form, the actions switched off, or a failed rights read gives no form (the chat goes on to the model).</summary>
        [Fact]
        public async Task GetFormOpen_NoRightNoRequestOffOrFailed_ReturnsNull()
        {
            var on = new AIChatSetting { ActionsEnabled = true };
            _repository.WritableFeatures = [];
            Assert.Null(await Service(setting: on, portal: _reachable).GetFormOpenAsync(AIChatLimits.DiocesePortal, "add a new announcement"));

            _repository.WritableFeatures = [AIActionFeatureIds.Diocese.Announcements];
            _repository.RightsRequests.Clear();
            Assert.Null(await Service(setting: on, portal: _reachable).GetFormOpenAsync(AIChatLimits.DiocesePortal, "how many parishes are there"));
            Assert.Empty(_repository.RightsRequests);

            Assert.Null(await Service(setting: new AIChatSetting { ActionsEnabled = false }, portal: _reachable).GetFormOpenAsync(AIChatLimits.DiocesePortal, "add a new announcement"));
            Assert.Empty(_repository.RightsRequests);

            _repository.RightsThrow = true;
            Assert.Null(await Service(setting: on, portal: _reachable).GetFormOpenAsync(AIChatLimits.DiocesePortal, "add a new announcement"));
        }

        /// <summary>Only a change word counts, in any of the texts; a question about data or a how-to with no change word does not.</summary>
        [Theory]
        [InlineData("how many parishes are there", false)]
        [InlineData("show me the announcements", false)]
        [InlineData("add a new announcement", true)]
        [InlineData("Actualizar el mensaje", true)]
        public void AsksForChange_ReadsTheChangeWords(string text, bool expected)
        {
            Assert.Equal(expected, AIAccessNotice.AsksForChange([text]));
            Assert.Equal(expected, AIAccessNotice.AsksForChange(["hello", text]));
            Assert.False(AIAccessNotice.AsksForChange([null, string.Empty]));
        }
    }
}
