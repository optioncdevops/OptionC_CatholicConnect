namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the access notice on pages outside the action catalog (<see cref="AIPageAccessCatalog"/>): a request to add or change something on a listed page is judged on that page only when it is clear which page it is, the rights
    /// read is the same as for the catalog pages, and the feature ids and titles are the ones the portals' own lists carry.
    /// </summary>
    public class AIPageAccessTests
    {
        private readonly FakeAIActionRepository _repository = new();
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionService> _logger = new();

        private AIActionService Service(UserContextData? user = null)
        {
            return new AIActionService(_repository, _chat, _portal, user ?? ChatTestData.DioceseUser(), Options.Create(new AIChatSetting()), Options.Create(new AIPortalApiSetting()), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero)), _logger);
        }

        private static string Source(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "..")), "src", .. parts]));
        }

        // ---- reading the message ----

        /// <summary>A change word and a word of a listed page find that page, in both languages and in the right portal.</summary>
        [Theory]
        [InlineData("diocese", "I want to add a new parish", 10)]
        [InlineData("diocese", "please edit the mission parish of Saint Paul", 11)]
        [InlineData("diocese", "update the bishop's message", 6)]
        [InlineData("diocese", "create an event for Advent", 60)]
        [InlineData("diocese", "publicar una noticia", 59)]
        [InlineData("parish", "How do I add a family?", 5)]
        [InlineData("parish", "register a baptism", 9)]
        [InlineData("parish", "edit the mass schedule", 57)]
        [InlineData("parish", "cambiar el horario de misas", 57)]
        [InlineData("parish", "delete a member", 6)]
        public void FindRequestedPages_ListedPage_FindsIt(string portal, string message, int featureId)
        {
            var found = AIAccessNotice.FindRequestedPages(portal, message);

            Assert.Equal(featureId, Assert.Single(found).FeatureId);
        }

        /// <summary>A catalog action always wins: an announcement for the parishes is judged on Announcements only, never on the Parish page.</summary>
        [Fact]
        public void FindRequestedPages_CatalogActionAlsoAsked_JudgesTheCatalogPageOnly()
        {
            var found = AIAccessNotice.FindRequestedPages(AIChatLimits.DiocesePortal, "create an announcement for the parishes");

            Assert.Equal(AIActionFeatureIds.Diocese.Announcements, Assert.Single(found).FeatureId);
        }

        /// <summary>A longer phrase of another page covers the short word: mission parish is the Mission Parish page, not also the Parish page.</summary>
        [Fact]
        public void FindRequestedPages_ShortWordInsideALongerPhrase_CountsForTheLongerPage()
        {
            Assert.Equal(AIPageFeatureIds.Diocese.MissionParish, Assert.Single(AIAccessNotice.FindRequestedPages(AIChatLimits.DiocesePortal, "add a mission parish")).FeatureId);
        }

        /// <summary>A catalog noun of several words names its page as a phrase, and its single words alone do not: the worship team and pastor message actions are found, "add a pastor" is not the pastor message page.</summary>
        [Theory]
        [InlineData("parish", "please add a worship team", 60)]
        [InlineData("parish", "update the pastor message", 91)]
        [InlineData("parish", "add a new mission parish", 34)]
        [InlineData("diocese", "create a news item for the parishes", 59)]
        [InlineData("diocese", "add a church event", 60)]
        [InlineData("parish", "add a new newsletter", 20)]
        [InlineData("parish", "create a circular", 116)]
        public void FindRequestedPages_PhraseNounOfAnAction_FindsItsPage(string portal, string message, int featureId)
        {
            Assert.Equal(featureId, Assert.Single(AIAccessNotice.FindRequestedPages(portal, message)).FeatureId);
        }

        /// <summary>A single word of a several-word noun is not enough to name the page.</summary>
        [Fact]
        public void FindRequestedPages_OneWordOfAPhraseNoun_NamesNoPage()
        {
            Assert.Empty(AIAccessNotice.FindRequestedActions(AIChatLimits.ParishPortal, "add a pastor"));
            Assert.Empty(AIAccessNotice.FindRequestedActions(AIChatLimits.ParishPortal, "add a team"));
        }

        /// <summary>An unclear request (two pages named) judges none, and so do a message with no change word, a word no page uses, and the other portal's page.</summary>
        [Theory]
        [InlineData("parish", "add a baptism for the family")]
        [InlineData("diocese", "how many parishes are there")]
        [InlineData("diocese", "add something")]
        [InlineData("diocese", "add a family")]
        [InlineData("parish", "add a vicariate")]
        [InlineData("event", "add a parish")]
        [InlineData("diocese", "")]
        public void FindRequestedPages_UnclearOrUnlisted_FindsNothing(string portal, string message)
        {
            Assert.Empty(AIAccessNotice.FindRequestedPages(portal, message));
        }

        /// <summary>The text names a listed page like a catalog page, in either language and with no placeholder left.</summary>
        [Fact]
        public void BuildPagesText_NamesThePage()
        {
            var denied = AIAccessNotice.FindRequestedPages(AIChatLimits.ParishPortal, "add a family");

            string english = AIAccessNotice.BuildPagesText(AIChatLimits.ParishPortal, "en", denied);
            string spanish = AIAccessNotice.BuildPagesText(AIChatLimits.ParishPortal, "es", denied);

            Assert.Contains("\"Families\"", english, StringComparison.Ordinal);
            Assert.Contains("Parish administrator", english, StringComparison.Ordinal);
            Assert.Contains("administrador de la parroquia", spanish, StringComparison.Ordinal);
            Assert.DoesNotContain("{", english + spanish, StringComparison.Ordinal);
        }

        // ---- the rights decide ----

        /// <summary>A role with no write right on the listed page gets the notice, from the same rights read, with only that page asked for.</summary>
        [Fact]
        public async Task GetAccessNotice_ListedPageNoWriteRight_GivesTheNotice()
        {
            _repository.WritableFeatures = [];

            string? notice = await Service(ChatTestData.ParishUser()).GetAccessNoticeAsync(AIChatLimits.ParishPortal, "How do I add a family?", "en");

            Assert.Contains("\"Families\"", notice, StringComparison.Ordinal);
            var request = Assert.Single(_repository.RightsRequests);
            Assert.Equal((ChatTestData.ParishId, "5"), (request.ParishId, request.FeatureIds));
        }

        /// <summary>A role that may write the listed page gets no notice, so the chat answers as before.</summary>
        [Fact]
        public async Task GetAccessNotice_ListedPageWithWriteRight_GivesNoNotice()
        {
            _repository.WritableFeatures = [5];

            Assert.Null(await Service(ChatTestData.ParishUser()).GetAccessNoticeAsync(AIChatLimits.ParishPortal, "How do I add a family?", "en"));
        }

        /// <summary>An unclear request reads no rights at all.</summary>
        [Fact]
        public async Task GetAccessNotice_UnclearRequest_ReadsNothing()
        {
            Assert.Null(await Service(ChatTestData.ParishUser()).GetAccessNoticeAsync(AIChatLimits.ParishPortal, "add something", "en"));

            Assert.Empty(_repository.RightsRequests);
        }

        // ---- the list is the portals' own ----

        /// <summary>Every listed page is a real feature of its portal with the title the menu shows: the id is in the portal's own list and its comment names the menu title.</summary>
        [Fact]
        public void Catalog_EveryPageIsAFeatureOfThePortalWithItsMenuTitle()
        {
            string diocese = Source("Services", "Diocese", "CatholicConnect.Diocese.Application", "Constants", "DioceseFeature.cs");
            string parish = Source("Services", "Parish", "CatholicConnect.Parish.Application", "Constants", "ParishFeature.cs");

            foreach (var page in AIPageAccessCatalog.All)
            {
                string source = page.Portal == AIChatLimits.DiocesePortal ? diocese : parish;
                var member = Regex.Match(source, $@"///[^\r\n]*\r?\n\s*(?<name>[A-Za-z0-9]+) = {page.FeatureId}(?![0-9])");
                Assert.True(member.Success, $"{page.Portal} feature {page.FeatureId} is not in the portal's list");
                string comment = Regex.Match(source, $@"<summary>(?<text>[^\r\n]*)</summary>\s*\r?\n\s*{member.Groups["name"].Value} = {page.FeatureId}(?![0-9])").Groups["text"].Value;
                string plain = comment.Replace("&amp;", "&", StringComparison.Ordinal);
                Assert.True(plain.Contains($"\"{page.PageTitle}\"", StringComparison.Ordinal) || plain.Contains(page.PageTitle, StringComparison.Ordinal), $"{page.Portal} feature {page.FeatureId}: '{page.PageTitle}' is not in '{comment}'");
            }
        }

        /// <summary>The list is well formed: one entry per page and portal, Title Case titles, nouns in comparable form, and none of the pages the action catalog already judges.</summary>
        [Fact]
        public void Catalog_IsWellFormed()
        {
            Assert.Equal(AIPageAccessCatalog.All.Count, AIPageAccessCatalog.All.Select(page => (page.Portal, page.FeatureId)).Distinct().Count());
            foreach (var page in AIPageAccessCatalog.All)
            {
                Assert.True(page.Portal is AIChatLimits.DiocesePortal or AIChatLimits.ParishPortal);
                Assert.All(page.PageTitle.Split(' '), word => Assert.True(char.IsUpper(word[0]), page.PageTitle));
                Assert.All(page.Nouns, noun => Assert.Equal(ConversionHelper.ToMatchingText(noun), noun));
                Assert.DoesNotContain(AIActionCatalog.ForPortal(page.Portal), action => action.FeatureId == page.FeatureId);
            }
        }
    }
}
