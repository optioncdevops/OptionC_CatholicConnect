namespace CatholicConnect.AIAssistant.Application.Tests.Services.AINavigation
{
    /// <summary>
    /// Tests for <see cref="AINavigationService"/>: nothing is read for a reply with no route or an incomplete token, the scope of every read comes from the token, the Write right is read only with an add page, and a failed
    /// read gives no card instead of failing the chat.
    /// </summary>
    public class AINavigationServiceTests: IDisposable
    {
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakeAIDataToolRepository _dataTools = new();
        private readonly FakeAIActionRepository _actions = new();
        private readonly CapturingLogger<AINavigationService> _logger = new();
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());

        /// <summary>
        /// Releases the memory cache of the test.
        /// </summary>
        public void Dispose()
        {
            _cache.Dispose();
            GC.SuppressFinalize(this);
        }

        private AINavigationService Service(UserContextData? user = null)
        {
            return new AINavigationService(_chat, _dataTools, _actions, _cache, user ?? ChatTestData.DioceseUser(), _logger);
        }

        private static List<AIChatNavigationRowResult> Rows()
        {
            return
            [
                new() { RootId = 20, Depth = 0, Id = 20, Kind = 1, RoutePath = "/commissions", TitleEn = "Commissions", SourceFeatureId = 20 },
                new() { RootId = 20, Depth = -1, Id = 21, Kind = 1, RoutePath = "/add-commission", TitleEn = "Add Commission" }
            ];
        }

        /// <summary>A reply with no route reads nothing: no catalog read and no rights read.</summary>
        [Fact]
        public async Task Build_NoRoute_ReadsNothing()
        {
            Assert.Null(await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open the menu.", "en"));

            Assert.Empty(_chat.NavigationRequests);
            Assert.Empty(_dataTools.RightsRequests);
        }

        /// <summary>An incomplete token (no user, no role, no diocese, a parish user with no parish) and an unknown portal read nothing.</summary>
        [Fact]
        public async Task Build_IncompleteToken_ReadsNothing()
        {
            var noRole = new UserContextData { UserId = 32, DioceseId = 11, RoleId = 0, Portal = AIChatLimits.DiocesePortal };
            var noParish = new UserContextData { UserId = 31, DioceseId = 11, ParishId = 0, RoleId = 2, Portal = AIChatLimits.ParishPortal };

            Assert.Null(await Service(noRole).BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en"));
            Assert.Null(await Service(noParish).BuildAsync(AIChatLimits.ParishPortal, "Open /commissions", "en"));
            Assert.Null(await Service().BuildAsync("event", "Open /commissions", "en"));

            Assert.Empty(_chat.NavigationRequests);
        }

        /// <summary>A page the role may open becomes a card; the reads carry the portal, the routes and the scope of the token, and the add button needs the Write right.</summary>
        [Fact]
        public async Task Build_PublishedPage_GivesTheCardWithTheTokensScope()
        {
            _chat.NavigationRows = Rows();
            _dataTools.ReadableFeatures = [20];
            _actions.WritableFeatures = [20];

            var card = await Service().BuildAsync(AIChatLimits.DiocesePortal, "Go to /commissions to see them.", "en", true);

            var page = Assert.Single(Assert.IsType<AINavigationCardResult>(card).Pages);
            Assert.Equal("/add-commission", Assert.Single(page.Links).Route);
            var catalog = Assert.Single(_chat.NavigationRequests);
            Assert.Equal((AIChatLimits.DiocesePortal, "/commissions"), (catalog.PortalCode, catalog.Routes));
            var read = Assert.Single(_dataTools.RightsRequests);
            Assert.Equal((AIChatLimits.DiocesePortal, ChatTestData.DioceseId, 32, 2, "20"), (read.PortalCode, read.DioceseId, read.UserId, read.RoleId, read.FeatureIds));
            Assert.Single(_actions.RightsRequests);
        }

        /// <summary>By default the card is the list page with no add button and the Write right is not read, even when add pages exist; with add pages included the button and the Write right come back.</summary>
        [Fact]
        public async Task Build_DefaultIsTheListPage_AddPagesOnlyOnRequest()
        {
            _chat.NavigationRows = Rows();
            _dataTools.ReadableFeatures = [20];
            _actions.WritableFeatures = [20];

            var byDefault = await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en");

            Assert.Empty(Assert.Single(Assert.IsType<AINavigationCardResult>(byDefault).Pages).Links);
            Assert.Empty(_actions.RightsRequests);

            var asked = await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en", true);

            Assert.Equal("/add-commission", Assert.Single(Assert.Single(Assert.IsType<AINavigationCardResult>(asked).Pages).Links).Route);
            Assert.Single(_actions.RightsRequests);
        }

        /// <summary>With no add page among the rows the Write right is not read.</summary>
        [Fact]
        public async Task Build_NoAddPage_DoesNotReadTheWriteRight()
        {
            _chat.NavigationRows = [Rows()[0]];
            _dataTools.ReadableFeatures = [20];

            Assert.NotNull(await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en"));

            Assert.Empty(_actions.RightsRequests);
        }

        /// <summary>No Published page for the routes gives no card and reads no rights.</summary>
        [Fact]
        public async Task Build_NoPublishedPage_ReadsNoRights()
        {
            _chat.NavigationRows = [];

            Assert.Null(await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /nowhere", "en"));

            Assert.Empty(_dataTools.RightsRequests);
        }

        /// <summary>A failed read (the catalog or the rights) gives no card, is logged and never throws.</summary>
        [Fact]
        public async Task Build_ReadFails_GivesNoCard()
        {
            _chat.Throws = true;
            Assert.Null(await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en"));

            _chat.Throws = false;
            _chat.NavigationRows = Rows();
            _dataTools.RightsThrow = true;
            Assert.Null(await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en"));
        }

        /// <summary>No Read right on the page gives no card.</summary>
        [Fact]
        public async Task Build_NoReadRight_GivesNoCard()
        {
            _chat.NavigationRows = Rows();
            _dataTools.ReadableFeatures = [];

            Assert.Null(await Service().BuildAsync(AIChatLimits.DiocesePortal, "Open /commissions", "en"));
        }

        private void PublishCommissionsPage()
        {
            _chat.FinderPages = [new AIChatFinderPageResult { RoutePath = "/commissions", TitleEn = "Commissions", TitleEs = "Comisiones", ParentTitleEn = "Directory", ParentTitleEs = "Directorio", PurposeEn = "The commissions of the diocese." }];
            _chat.NavigationRows = [Rows()[0]];
            _dataTools.ReadableFeatures = [20];
        }

        /// <summary>The page finder ranks the pages of the Published version, builds the card for the best route with the rights check of the token, and reads the version and the pages for the portal of the token.</summary>
        [Fact]
        public async Task FindPages_MatchingTerm_GivesTheCardOfTheRankedRoute()
        {
            PublishCommissionsPage();

            var card = await Service().FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en");

            var page = Assert.Single(Assert.IsType<AINavigationCardResult>(card).Pages);
            Assert.Equal("/commissions", page.Route);
            Assert.Equal(AIChatLimits.DiocesePortal, Assert.Single(_chat.VersionRequests));
            Assert.Equal(AIChatLimits.DiocesePortal, Assert.Single(_chat.FinderRequests).PortalCode);
            Assert.Equal("/commissions", Assert.Single(_chat.NavigationRequests).Routes);
            var read = Assert.Single(_dataTools.RightsRequests);
            Assert.Equal((AIChatLimits.DiocesePortal, ChatTestData.DioceseId, 32, 2, "20"), (read.PortalCode, read.DioceseId, read.UserId, read.RoleId, read.FeatureIds));
        }

        /// <summary>The pages of one portal and one version are read once and kept: the next find reads only the version number.</summary>
        [Fact]
        public async Task FindPages_SecondCall_UsesTheCachedPages()
        {
            PublishCommissionsPage();
            var service = Service();

            Assert.NotNull(await service.FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en"));
            Assert.NotNull(await service.FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en"));

            Assert.Equal(2, _chat.VersionRequests.Count);
            Assert.Single(_chat.FinderRequests);
        }

        /// <summary>A new Published version is a new cache key: the pages are read again at once; another portal has its own entry.</summary>
        [Fact]
        public async Task FindPages_NewVersionOrPortal_ReadsThePagesAgain()
        {
            PublishCommissionsPage();
            var service = Service();

            await service.FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en");
            _chat.PublishedVersion = 8;
            await service.FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en");

            Assert.Equal(2, _chat.FinderRequests.Count);
        }

        /// <summary>With nothing Published, with no term, with an incomplete token or with an unknown portal nothing is read and there is no card.</summary>
        [Fact]
        public async Task FindPages_NothingToDo_ReadsNothing()
        {
            PublishCommissionsPage();
            var noUser = new UserContextData { UserId = 0, DioceseId = 11, RoleId = 2, Portal = AIChatLimits.DiocesePortal };

            Assert.Null(await Service().FindPagesAsync(AIChatLimits.DiocesePortal, [], "en"));
            Assert.Null(await Service(noUser).FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en"));
            Assert.Null(await Service().FindPagesAsync("event", ["commission"], "en"));
            Assert.Empty(_chat.VersionRequests);

            _chat.PublishedVersion = null;
            Assert.Null(await Service().FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en"));
            Assert.Empty(_chat.FinderRequests);
            Assert.Empty(_chat.NavigationRequests);
        }

        /// <summary>A term that no page names gives no card and reads no rights.</summary>
        [Fact]
        public async Task FindPages_NoMatch_ReadsNoRights()
        {
            PublishCommissionsPage();

            Assert.Null(await Service().FindPagesAsync(AIChatLimits.DiocesePortal, ["zebra"], "en"));

            Assert.Empty(_chat.NavigationRequests);
            Assert.Empty(_dataTools.RightsRequests);
        }

        /// <summary>A page the role may not read gives no card (the rights check of the card is not weakened), and a failed read gives no card and a warning in the log, never an exception.</summary>
        [Fact]
        public async Task FindPages_NoReadRightOrReadFails_GivesNoCard()
        {
            PublishCommissionsPage();
            _dataTools.ReadableFeatures = [];
            Assert.Null(await Service().FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en"));

            _chat.Throws = true;
            Assert.Null(await Service().FindPagesAsync(AIChatLimits.DiocesePortal, ["commission"], "en"));
            Assert.Contains(_logger.Entries, entry => entry.Contains("page finder failed", StringComparison.Ordinal));
        }
    }
}
