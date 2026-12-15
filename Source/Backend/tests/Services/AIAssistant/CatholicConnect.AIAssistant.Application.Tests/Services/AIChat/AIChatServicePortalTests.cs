namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Portal isolation tests of <see cref="AIChatService"/> and <see cref="AIChatPortal"/>: the portal (Diocese or Parish), the diocese, the parish and the account come only from the verified token,
    /// a token that is not clearly of one of the two portals is refused with no database call, a conversation of the other portal or account is never visible, and every lookup (rules pack, page pack,
    /// published routes, FAQ) is made for the portal of the token and nothing else.
    /// </summary>
    public class AIChatServicePortalTests
    {
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _modelCall = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly CapturingLogger<AIChatService> _logger = new();
        private readonly FakeNavigationService _navigation = new();

        private AIChatService Service(UserContextData user)
        {
            return new AIChatService(_repository, _calls, _modelCall, _faq, user, Options.Create(new AIChatSetting()), new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), _navigation, _logger);
        }

        private static AIChatMessageDTO Message(string route = "/families", long? conversationId = null)
        {
            return new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = route, ConversationId = conversationId };
        }

        /// <summary>
        /// Gets the tokens that are not clearly a Diocese or a Parish portal token: no portal claim (an Event or Donor token that shares the audience, with a parish id or without), a parish id on a diocese
        /// claim, no parish id on a parish claim, an unknown portal, no diocese and no user.
        /// </summary>
        /// <returns>One user context per row.</returns>
        public static IEnumerable<object[]> InconsistentTokens()
        {
            yield return [new UserContextData { UserId = 31, DioceseId = 11, ParishId = 22, Portal = string.Empty }];
            yield return [new UserContextData { UserId = 31, DioceseId = 11, ParishId = 0, Portal = string.Empty }];
            yield return [new UserContextData { UserId = 31, DioceseId = 11, ParishId = 22, Portal = AIChatLimits.DiocesePortal }];
            yield return [new UserContextData { UserId = 31, DioceseId = 11, ParishId = 0, Portal = AIChatLimits.ParishPortal }];
            yield return [new UserContextData { UserId = 31, DioceseId = 11, ParishId = 22, Portal = "event" }];
            yield return [new UserContextData { UserId = 31, DioceseId = 0, ParishId = 22, Portal = AIChatLimits.ParishPortal }];
            yield return [new UserContextData { UserId = 0, DioceseId = 11, ParishId = 22, Portal = AIChatLimits.ParishPortal }];
        }

        /// <summary>
        /// The portal resolver accepts exactly the two consistent combinations and nothing else.
        /// </summary>
        [Fact]
        public void Resolve_OnlyAConsistentPortalToken_GivesAPortal()
        {
            Assert.Equal(AIChatLimits.ParishPortal, AIChatPortal.Resolve(ChatTestData.ParishUser()));
            Assert.Equal(AIChatLimits.DiocesePortal, AIChatPortal.Resolve(ChatTestData.DioceseUser()));
            Assert.All(InconsistentTokens(), row => Assert.Null(AIChatPortal.Resolve((UserContextData)row[0])));
        }

        /// <summary>
        /// The access request of a parish user carries the parish id and the access request of a diocese user carries no parish: a parish token can never resolve the diocese account and the reverse.
        /// </summary>
        [Fact]
        public void BuildAccessRequest_ParishAndDioceseTokens_SendOnlyTheirOwnScope()
        {
            var parish = AIChatPortal.BuildAccessRequest(ChatTestData.ParishUser(), 3);
            var diocese = AIChatPortal.BuildAccessRequest(ChatTestData.DioceseUser(), null);

            Assert.NotNull(parish);
            Assert.NotNull(diocese);
            Assert.Equal((11, 22, 31, 3), (parish.DioceseId, parish.ParishId, parish.UserId, parish.RequestedModelId));
            Assert.Equal((11, 32), (diocese.DioceseId, diocese.UserId));
            Assert.Null(diocese.ParishId);
            Assert.Null(AIChatPortal.BuildAccessRequest(new UserContextData { UserId = 31, DioceseId = 11, ParishId = 22 }, null));
        }

        /// <summary>
        /// The account the access check returned must be the one of the token's portal: the parish account for a parish user, the diocese account (no parish) for a diocese user.
        /// </summary>
        [Fact]
        public void IsOwnAccount_OnlyTheAccountOfThePortalOfTheToken_IsOwn()
        {
            var parishAccount = ChatTestData.OkAccess();
            var dioceseAccount = ChatTestData.OkAccess();
            dioceseAccount.AccountParishId = null;
            var otherParish = ChatTestData.OkAccess();
            otherParish.AccountParishId = 99;
            var otherDiocese = ChatTestData.OkAccess();
            otherDiocese.AccountParishId = null;
            otherDiocese.AccountDioceseId = 12;

            Assert.True(AIChatPortal.IsOwnAccount(ChatTestData.ParishUser(), parishAccount));
            Assert.False(AIChatPortal.IsOwnAccount(ChatTestData.ParishUser(), dioceseAccount));
            Assert.False(AIChatPortal.IsOwnAccount(ChatTestData.ParishUser(), otherParish));
            Assert.True(AIChatPortal.IsOwnAccount(ChatTestData.DioceseUser(), dioceseAccount));
            Assert.False(AIChatPortal.IsOwnAccount(ChatTestData.DioceseUser(), parishAccount));
            Assert.False(AIChatPortal.IsOwnAccount(ChatTestData.DioceseUser(), otherDiocese));
            Assert.False(AIChatPortal.IsOwnAccount(ChatTestData.ParishUser(), new AIChatAccessResult { AccountParishId = 22 }));
        }

        /// <summary>
        /// A token that is not clearly of one portal is refused by every chat action with no database call, no provider call and nothing stored.
        /// </summary>
        /// <param name="user">The inconsistent token.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [MemberData(nameof(InconsistentTokens))]
        public async Task EveryAction_InconsistentToken_IsRefusedWithNoDatabaseCall(UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(user);
            var send = await Service(user).SendAIChatMessageAsync(Message());
            var list = await Service(user).GetAIChatConversationListAsync(new AIChatConversationQueryDTO());
            var get = await Service(user).GetAIChatConversationByIdAsync(new AIChatConversationKeyDTO { Id = 5 });
            var start = await Service(user).StartAIChatConversationAsync(new AIChatStartConversationDTO());
            var models = await Service(user).GetAIChatModelListAsync();

            int expected = user.UserId > 0 ? ErrorCodes.Forbidden : ErrorCodes.UnAuthorized;
            ResultArgs[] results = [send, list, get, start, models];
            Assert.All(results, result => Assert.Equal(expected, result.StatusCode));
            Assert.Empty(_repository.AccessRequests);
            Assert.Empty(_repository.RulesRequests);
            Assert.Empty(_repository.PageRequests);
            Assert.Empty(_repository.Started);
            Assert.Empty(_repository.Stored);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_faq.Lookups);
        }

        /// <summary>
        /// A parish token reaches only the parish: the access check gets the parish id, and the rules pack, the page pack, the published routes and the FAQ are asked for the parish portal, never for the diocese.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ParishToken_ReachesOnlyTheParishPortal()
        {
            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message());

            Assert.Equal(22, Assert.Single(_repository.AccessRequests).ParishId);
            Assert.Equal([AIChatLimits.ParishPortal], _repository.RulesRequests);
            Assert.Equal([AIChatLimits.ParishPortal], _repository.PageRequests.Select(request => request.PortalCode));
            Assert.Equal([AIChatLimits.ParishPortal], _repository.RouteRequests);
            Assert.Equal([AIChatLimits.ParishPortal], _faq.Lookups.Select(request => request.PortalCode));
            Assert.Equal([AIChatLimits.ParishPortal], _faq.ModelAnswers.Select(request => request.PortalCode));
        }

        /// <summary>
        /// A diocese token reaches only the diocese: the access check gets no parish id and every lookup is for the diocese portal, never for the parish.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_DioceseToken_ReachesOnlyTheDiocesePortal()
        {
            _repository.Access!.AccountParishId = null;

            await Service(ChatTestData.DioceseUser()).SendAIChatMessageAsync(Message());

            Assert.Null(Assert.Single(_repository.AccessRequests).ParishId);
            Assert.Equal([AIChatLimits.DiocesePortal], _repository.RulesRequests);
            Assert.Equal([AIChatLimits.DiocesePortal], _repository.PageRequests.Select(request => request.PortalCode));
            Assert.Equal([AIChatLimits.DiocesePortal], _repository.RouteRequests);
            Assert.Equal([AIChatLimits.DiocesePortal], _faq.Lookups.Select(request => request.PortalCode));
        }

        /// <summary>
        /// The access check answers with an account that is not the account of the portal of the token (the diocese account for a parish user, the parish account for a diocese user): the chat is refused, no model is called and nothing is stored.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryAction_AccountOfTheOtherPortal_IsRefused()
        {
            _repository.Access!.AccountParishId = null;
            var parishUserSend = await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message());
            var parishUserList = await Service(ChatTestData.ParishUser()).GetAIChatConversationListAsync(new AIChatConversationQueryDTO());
            _repository.Access.AccountParishId = 22;
            var dioceseUserSend = await Service(ChatTestData.DioceseUser()).SendAIChatMessageAsync(Message());
            var dioceseUserStart = await Service(ChatTestData.DioceseUser()).StartAIChatConversationAsync(new AIChatStartConversationDTO());

            ResultArgs[] results = [parishUserSend, parishUserList, dioceseUserSend, dioceseUserStart];
            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_repository.Stored);
            Assert.Empty(_repository.Started);
            Assert.Empty(_repository.ListRequests);
            Assert.Empty(_repository.PageRequests);
        }

        /// <summary>
        /// A question about another page: the help of the related page the lookup names is added after the help of the page the user is on, in its own block, and the page the user is on is passed to the lookup so it is not repeated.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_RelatedPage_AddsItsHelpAfterTheCurrentPage()
        {
            _repository.PortalPages = new Dictionary<(string Portal, string Route), AIChatKnowledgeResult>
            {
                [(AIChatLimits.ParishPortal, "/")] = new() { VersionId = 1, VersionNumber = 1, PageCode = "dashboard", PackText = "P|/|Dashboard|Panel|Home|The home page." },
                [(AIChatLimits.ParishPortal, "/diocese-calendar")] = new() { VersionId = 1, VersionNumber = 1, PageCode = "diocese-calendar", PackText = "P|/diocese-calendar|Diocese Calendar|Calendario|Administration|The calendar of the events." }
            };
            _navigation.RelatedRoutes = ["/diocese-calendar"];

            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message("/"));

            Assert.Equal("/", Assert.Single(_navigation.RelatedCurrentRoutes));
            var blocks = Assert.Single(_modelCall.Requests).SystemBlocks;
            int pageIndex = blocks.ToList().FindIndex(block => block.Text.StartsWith(AIChatPrompt.PageLead, StringComparison.Ordinal));
            Assert.True(pageIndex >= 0);
            Assert.StartsWith(AIChatPrompt.RelatedLead, blocks[pageIndex + 1].Text, StringComparison.Ordinal);
            Assert.Contains("The calendar of the events.", blocks[pageIndex + 1].Text, StringComparison.Ordinal);
            Assert.DoesNotContain("The home page.", blocks[pageIndex + 1].Text, StringComparison.Ordinal);
        }

        /// <summary>
        /// The model names the related page by its menu path and not by its route: the card is then built from the related page whose help it was given, so the user still gets the menu path and the Open button. A reply that names a route
        /// keeps the card built from that route and the related page is not asked for again.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ReplyWithoutARoute_BuildsTheCardOfTheRelatedPage()
        {
            _repository.PortalPages = new Dictionary<(string Portal, string Route), AIChatKnowledgeResult>
            {
                [(AIChatLimits.ParishPortal, "/families")] = new() { VersionId = 1, VersionNumber = 1, PageCode = "families", PackText = "P|/families|Families|Familias|Parish|The families." }
            };
            _navigation.RelatedRoutes = ["/families"];
            _modelCall.Response = ChatTestData.Answer("Open Main Menu > Parish > Families and choose Add Family.");

            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message("/"));

            Assert.Equal(["/families"], Assert.Single(_navigation.RouteRequests));
        }

        /// <summary>
        /// The routes the model writes serve the card and the screening, but the user reads page names: the returned and the stored reply hold the page name in bold, no route and no closing "Pages:" line, and the card was
        /// still built from the raw reply.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ReplyWithRoutes_ReturnsAndStoresPageNamesOnly()
        {
            _repository.PortalPages = new Dictionary<(string Portal, string Route), AIChatKnowledgeResult>();
            _navigation.Titles["/families"] = "Families";
            _modelCall.Response = ChatTestData.Answer("Open `/families` to see them (`/families`).\n\nPages: /families");

            var result = await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message("/"));

            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.Equal("Open **Families** to see them.", reply.Reply);
            Assert.Equal("Open **Families** to see them.", _repository.Stored[1].Content);
            Assert.Contains("/families", Assert.Single(_navigation.Replies), StringComparison.Ordinal);
        }

        /// <summary>
        /// A question about the whole system adds the menu map of the portal to the prompt, after the page block; an ordinary question asks for no map and the prompt has no overview block.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_OverviewQuestion_AddsThePortalMapBlockOnlyForIt()
        {
            _navigation.PortalMap = "Directory: Parish, Vicariates";
            _modelCall.Response = ChatTestData.Answer("This portal helps the office.");

            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(new AIChatMessageDTO { Message = "Give me an overview of the system", RoutePath = "/" });
            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message("/"));

            Assert.Equal(["en"], _navigation.PortalMapRequests);
            Assert.Equal(2, _modelCall.Requests.Count);
            Assert.Contains(_modelCall.Requests[0].SystemBlocks, block => block.Text == $"{AIChatPrompt.OverviewLead}Directory: Parish, Vicariates");
            Assert.DoesNotContain(_modelCall.Requests[1].SystemBlocks, block => block.Text.StartsWith(AIChatPrompt.OverviewLead, StringComparison.Ordinal));
        }

        /// <summary>
        /// A related route that has no Published pack adds no block, and a message with no related page leaves the prompt as it was.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_RelatedRouteWithNoPack_AddsNoBlock()
        {
            _repository.PortalPages = new Dictionary<(string Portal, string Route), AIChatKnowledgeResult>();
            _navigation.RelatedRoutes = ["/unknown-page"];

            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message("/"));

            var blocks = Assert.Single(_modelCall.Requests).SystemBlocks;
            Assert.DoesNotContain(blocks, block => block.Text.StartsWith(AIChatPrompt.RelatedLead, StringComparison.Ordinal));
        }

        /// <summary>
        /// A route sent by the client that exists only in the other portal finds no page pack: the pack is asked for the token's portal and the route, the prompt carries the "no published help" block, and the other portal's page text is never in the prompt.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_RouteOfTheOtherPortal_YieldsNoPagePack()
        {
            _repository.PortalPages = new Dictionary<(string Portal, string Route), AIChatKnowledgeResult>
            {
                [(AIChatLimits.DiocesePortal, "/priests")] = new() { VersionId = 1, VersionNumber = 1, PageCode = "priests", PackText = "P|/priests|Priests|Sacerdotes|Diocese|Lists the priests." }
            };

            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message("/priests"));

            var request = Assert.Single(_repository.PageRequests);
            Assert.Equal((AIChatLimits.ParishPortal, "/priests"), (request.PortalCode, request.RoutePath));
            var blocks = Assert.Single(_modelCall.Requests).SystemBlocks;
            Assert.Equal(AIChatPrompt.NoPageBlock, blocks[2].Text);
            Assert.DoesNotContain("Lists the priests.", string.Concat(blocks.Select(block => block.Text)), StringComparison.Ordinal);
        }

        /// <summary>
        /// The same route finds its pack for the portal that owns it, so the previous test proves the portal filter and not a missing pack.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_RouteOfThisPortal_FindsThePagePack()
        {
            _repository.Access!.AccountParishId = null;
            _repository.PortalPages = new Dictionary<(string Portal, string Route), AIChatKnowledgeResult>
            {
                [(AIChatLimits.DiocesePortal, "/priests")] = new() { VersionId = 1, VersionNumber = 1, PageCode = "priests", PackText = "P|/priests|Priests|Sacerdotes|Diocese|Lists the priests." }
            };

            await Service(ChatTestData.DioceseUser()).SendAIChatMessageAsync(Message("/priests"));

            var blocks = Assert.Single(_modelCall.Requests).SystemBlocks;
            Assert.Contains("Lists the priests.", blocks[2].Text, StringComparison.Ordinal);
        }

        /// <summary>
        /// A reply of a parish chat that links a route published only by the diocese portal is replaced by the standard text, because the published routes are read for the token's portal only.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ReplyLinksARouteOfTheOtherPortal_IsReplaced()
        {
            _repository.PortalRoutes = new Dictionary<string, List<string>>
            {
                [AIChatLimits.ParishPortal] = ["/families"],
                [AIChatLimits.DiocesePortal] = ["/families", "/priests"]
            };
            _modelCall.Response = ChatTestData.Answer("Open /priests and choose Add.");

            var result = await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message());

            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.True(reply.IsRefused);
            Assert.DoesNotContain("/priests", reply.Reply, StringComparison.Ordinal);
            Assert.Equal([AIChatLimits.ParishPortal], _repository.RouteRequests);
        }

        /// <summary>
        /// A conversation of another account (the other portal) is "not found" for send and for read: the owner check includes the account of the token, no model is called and nothing is stored.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ConversationOfTheOtherPortal_SendAndGet_AreNotFound()
        {
            _repository.Conversation = new AIChatConversationResult { Id = 8, AccountId = 99, Title = "Other portal" };

            var send = await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message(conversationId: 8));
            var get = await Service(ChatTestData.ParishUser()).GetAIChatConversationByIdAsync(new AIChatConversationKeyDTO { Id = 8 });

            Assert.Equal(ErrorCodes.NotFound, send.StatusCode);
            Assert.Equal(AIChatMessages.ConversationNotFound, send.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, get.StatusCode);
            Assert.Equal([(8L, 31, 5), (8L, 31, 5)], _repository.ConversationReads);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_repository.Stored);
            Assert.Empty(_repository.Started);
            Assert.Empty(_calls.Usage);
        }

        /// <summary>
        /// The list asks only for the resolved account, and every stored message and started conversation carries the resolved account too, never a value from the request.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Conversations_AreAlwaysScopedToTheResolvedAccount()
        {
            await Service(ChatTestData.ParishUser()).GetAIChatConversationListAsync(new AIChatConversationQueryDTO());
            await Service(ChatTestData.ParishUser()).StartAIChatConversationAsync(new AIChatStartConversationDTO());
            await Service(ChatTestData.ParishUser()).SendAIChatMessageAsync(Message());

            Assert.Equal([(31, 5)], _repository.ListRequests);
            Assert.NotEmpty(_repository.Started);
            Assert.All(_repository.Started, started => Assert.Equal(5, started.AccountId));
            Assert.NotEmpty(_repository.Stored);
            Assert.All(_repository.Stored, stored => Assert.Equal(5, stored.AccountId));
        }

        /// <summary>
        /// No request DTO of the portal chat has a property that could carry a portal, an account, a diocese, a parish, a user or a tenant, so a future field cannot slip in: only the listed properties exist.
        /// </summary>
        [Fact]
        public void RequestDtos_CarryNoPortalOrTenantIdentifier()
        {
            string[] forbidden = ["Portal", "PortalCode", "Account", "AccountId", "Diocese", "DioceseId", "Parish", "ParishId", "Tenant", "TenantId", "TenantType", "UserId", "CredentialId", "ProviderId", "ProviderIds"];
            var expected = new Dictionary<Type, string[]>
            {
                [typeof(AIChatMessageDTO)] = ["ConversationId", "Message", "RoutePath", "ModelId"],
                [typeof(AIChatStartConversationDTO)] = ["ModelId"],
                [typeof(AIChatConversationKeyDTO)] = ["Id"],
                [typeof(AIChatConversationQueryDTO)] = ["PageNumber", "PageSize", "Search", "SortBy", "SortDescending", "FavoritesOnly"],
                [typeof(AIChatFavoriteDTO)] = ["Id", "IsFavorite"]
            };

            foreach (var (type, names) in expected)
            {
                var properties = type.GetProperties().Select(property => property.Name).ToList();
                Assert.Equal([.. names.OrderBy(name => name)], [.. properties.OrderBy(name => name)]);
                Assert.Empty(properties.Intersect(forbidden));
            }
        }
    }
}
