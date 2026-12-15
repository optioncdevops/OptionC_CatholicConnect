namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAIChatRepository: it answers with configured values, records the calls and the stored messages and throws when told to.
    /// </summary>
    public sealed class FakeAIChatRepository: IAIChatRepository
    {
        /// <summary>Gets or sets the access answer.</summary>
        public AIChatAccessResult? Access { get; set; } = ChatTestData.OkAccess();

        /// <summary>Gets or sets the rules pack; null means none.</summary>
        public AIChatRulesPackResult? Rules { get; set; } = ChatTestData.Rules();

        /// <summary>Gets or sets the page pack; null means the page is not published.</summary>
        public AIChatKnowledgeResult? Page { get; set; } = new() { VersionId = 1, VersionNumber = 1, PageCode = "families", PackText = "P|/families|Families|Familias|Parish|Lists the families." };

        /// <summary>Gets or sets the published routes.</summary>
        public List<string> Routes { get; set; } = ["/families", "/events"];

        /// <summary>Gets or sets the names of other organizations found in a reply.</summary>
        public List<string> ForeignNames { get; set; } = [];

        /// <summary>Gets or sets the names the in-memory list of organization names is built from.</summary>
        public List<string> AllTenantNames { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the read of every organization name throws.</summary>
        public bool AllNamesThrow { get; set; }

        /// <summary>Gets the number of reads of every organization name.</summary>
        public int AllNamesReads { get; private set; }

        /// <summary>Gets or sets the answers from the FAQ the user received today.</summary>
        public AIChatDailyFaqCountResult FaqCount { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether the daily FAQ count throws.</summary>
        public bool FaqCountThrows { get; set; }

        /// <summary>Gets the number of daily FAQ count reads.</summary>
        public int FaqCountReads { get; private set; }

        /// <summary>Gets or sets the conversation of the user; null means there is none.</summary>
        public AIChatConversationResult? Conversation { get; set; }

        /// <summary>Gets or sets the earlier messages.</summary>
        public List<AIChatMessageResult> Messages { get; set; } = [];

        /// <summary>Gets or sets the page of conversations.</summary>
        public PagedResult<AIChatConversationResult> ConversationPage { get; set; } = new();

        /// <summary>Gets or sets the identifier of a started conversation.</summary>
        public long StartedId { get; set; } = 500;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether only the read of the foreign organization names throws (the screen of an answer fails after the provider answered).</summary>
        public bool ForeignNamesThrow { get; set; }

        /// <summary>Gets or sets a value indicating whether only the storing of a message throws.</summary>
        public bool StoreThrows { get; set; }

        /// <summary>Gets the access requests received.</summary>
        public List<AIAssistantDTO> AccessRequests { get; } = [];

        /// <summary>Gets the page pack requests received.</summary>
        public List<AIChatKnowledgeDTO> PageRequests { get; } = [];

        /// <summary>Gets the portal codes the rules pack was read for.</summary>
        public List<string> RulesRequests { get; } = [];

        /// <summary>Gets the conversation reads received (the key and the user).</summary>
        public List<(long Id, int UserId, int AccountId)> ConversationReads { get; } = [];

        /// <summary>Gets the conversations started.</summary>
        public List<AIChatStartDTO> Started { get; } = [];

        /// <summary>Gets the messages stored.</summary>
        public List<AIChatMessageStoreDTO> Stored { get; } = [];

        /// <summary>Gets the list requests received (the user and the account).</summary>
        public List<(int UserId, int AccountId)> ListRequests { get; } = [];

        /// <summary>Gets the foreign-name requests received.</summary>
        public List<AIChatForeignNamesDTO> ForeignRequests { get; } = [];

        /// <summary>Gets or sets the model calls made today that the daily count returns.</summary>
        public AIChatDailyCountResult DailyCounts { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether only the daily count throws.</summary>
        public bool DailyCountThrows { get; set; }

        /// <summary>Gets the daily count requests received (the account and the user).</summary>
        public List<(int AccountId, int UserId)> DailyRequests { get; } = [];

        /// <summary>
        /// Throws when the fake is told to.
        /// </summary>
        public void Check()
        {
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>
        /// Returns the configured access answer.
        /// </summary>
        /// <param name="access">The access request.</param>
        /// <returns>The configured answer.</returns>
        public Task<AIChatAccessResult?> ResolveChatAccessAsync(AIAssistantDTO access)
        {
            Check();
            AccessRequests.Add(access);
            return Task.FromResult(Access);
        }

        /// <summary>
        /// Returns the configured page pack.
        /// </summary>
        /// <param name="input">The portal and route.</param>
        /// <returns>The configured pack.</returns>
        public Task<AIChatKnowledgeResult?> GetPagePackAsync(AIChatKnowledgeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Check();
            PageRequests.Add(input);
            return Task.FromResult(PortalPages is null ? Page : PortalPages.GetValueOrDefault((input.PortalCode, input.RoutePath)));
        }

        /// <summary>
        /// Returns the configured rules pack.
        /// </summary>
        /// <param name="portalCode">The portal code.</param>
        /// <returns>The configured pack.</returns>
        public Task<AIChatRulesPackResult?> GetRulesPackAsync(string portalCode)
        {
            Check();
            RulesRequests.Add(portalCode);
            return Task.FromResult(Rules);
        }

        /// <summary>
        /// Returns the configured routes.
        /// </summary>
        /// <param name="portalCode">The portal code.</param>
        /// <returns>The routes.</returns>
        public Task<List<string>> GetPublishedRoutesAsync(string portalCode)
        {
            Check();
            RouteRequests.Add(portalCode);
            return Task.FromResult(PortalRoutes is null ? Routes : PortalRoutes.GetValueOrDefault(portalCode) ?? []);
        }

        /// <summary>Gets or sets the rows the navigation read returns.</summary>
        public List<AIChatNavigationRowResult> NavigationRows { get; set; } = [];

        /// <summary>Gets the navigation reads made.</summary>
        public List<AIChatNavigationDTO> NavigationRequests { get; } = [];

        /// <summary>
        /// Records the read and returns the configured rows.
        /// </summary>
        /// <param name="input">The portal and the routes.</param>
        /// <returns>The rows.</returns>
        public Task<List<AIChatNavigationRowResult>> GetNavigationPagesAsync(AIChatNavigationDTO input)
        {
            Check();
            NavigationRequests.Add(input);
            return Task.FromResult(NavigationRows);
        }

        /// <summary>Gets or sets the Published version number the version read returns; null means nothing is Published.</summary>
        public int? PublishedVersion { get; set; } = 7;

        /// <summary>Gets the portals the Published version was read for.</summary>
        public List<string> VersionRequests { get; } = [];

        /// <summary>
        /// Records the read and returns the configured version number.
        /// </summary>
        /// <param name="portalCode">The portal code.</param>
        /// <returns>The version number, or null.</returns>
        public Task<int?> GetPublishedVersionAsync(string portalCode)
        {
            Check();
            VersionRequests.Add(portalCode);
            return Task.FromResult(PublishedVersion);
        }

        /// <summary>Gets or sets the pages the page finder read returns.</summary>
        public List<AIChatFinderPageResult> FinderPages { get; set; } = [];

        /// <summary>Gets the page finder reads made.</summary>
        public List<AIChatFinderDTO> FinderRequests { get; } = [];

        /// <summary>
        /// Records the read and returns the configured pages.
        /// </summary>
        /// <param name="input">The portal.</param>
        /// <returns>The pages.</returns>
        public Task<List<AIChatFinderPageResult>> GetFinderPagesAsync(AIChatFinderDTO input)
        {
            Check();
            FinderRequests.Add(input);
            return Task.FromResult(FinderPages);
        }

        /// <summary>
        /// Returns the configured foreign names.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>The names.</returns>
        public Task<List<string>> GetForeignTenantNamesAsync(AIChatForeignNamesDTO input)
        {
            Check();
            if (ForeignNamesThrow)
            {
                throw new InvalidOperationException("fake failure");
            }

            ForeignRequests.Add(input);
            return Task.FromResult(ForeignNames);
        }

        /// <summary>
        /// Returns the configured conversation.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The conversation.</returns>
        public Task<AIChatConversationResult?> GetConversationAsync(AIChatConversationKeyDTO key, int userId, int accountId)
        {
            Check();
            ArgumentNullException.ThrowIfNull(key);
            ConversationReads.Add((key.Id, userId, accountId));
            return Task.FromResult(Conversation is not null && Conversation.AccountId != accountId ? null : Conversation);
        }

        /// <summary>
        /// Returns the configured page.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<AIChatConversationResult>> GetConversationListAsync(AIChatConversationQueryDTO query, int userId, int accountId)
        {
            Check();
            ListRequests.Add((userId, accountId));
            return Task.FromResult(ConversationPage);
        }

        /// <summary>
        /// Returns the configured messages.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>The messages.</returns>
        public Task<List<AIChatMessageResult>> GetMessagesAsync(AIChatMessageStoreDTO input)
        {
            Check();
            return Task.FromResult(Messages);
        }

        /// <summary>
        /// Returns the configured daily counts.
        /// </summary>
        /// <param name="accountId">The account.</param>
        /// <param name="userId">The user.</param>
        /// <returns>The counts.</returns>
        public Task<AIChatDailyCountResult> GetDailyModelCallCountAsync(int accountId, int userId)
        {
            Check();
            if (DailyCountThrows)
            {
                throw new InvalidOperationException("fake failure");
            }

            DailyRequests.Add((accountId, userId));
            return Task.FromResult(DailyCounts);
        }

        /// <summary>
        /// Returns the configured daily FAQ count.
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <returns>The count.</returns>
        public Task<AIChatDailyFaqCountResult> GetDailyFaqAnswerCountAsync(int userId)
        {
            Check();
            FaqCountReads++;
            return FaqCountThrows ? throw new InvalidOperationException("fake failure") : Task.FromResult(FaqCount);
        }

        /// <summary>
        /// Returns the configured organization names.
        /// </summary>
        /// <returns>The names.</returns>
        public Task<List<string>> GetAllTenantNamesAsync()
        {
            Check();
            AllNamesReads++;
            return AllNamesThrow ? throw new InvalidOperationException("fake failure") : Task.FromResult(AllTenantNames);
        }

        /// <summary>
        /// Records a started conversation.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>The configured identifier.</returns>
        public Task<AIChatIdResult> StartConversationAsync(AIChatStartDTO input)
        {
            Check();
            Started.Add(input);
            return Task.FromResult(new AIChatIdResult { Id = StartedId });
        }

        /// <summary>
        /// Records a stored message.
        /// </summary>
        /// <param name="input">The message.</param>
        /// <returns>An identifier.</returns>
        public Task<AIChatIdResult> AddMessageAsync(AIChatMessageStoreDTO input)
        {
            Check();
            if (StoreThrows)
            {
                throw new InvalidOperationException("fake failure");
            }

            Stored.Add(input);
            return Task.FromResult(new AIChatIdResult { Id = Stored.Count });
        }

        /// <summary>Gets the renames the fake was asked for.</summary>
        public List<(AIChatRenameDTO Input, int UserId, int AccountId)> Renames { get; } = [];

        /// <summary>Gets the removals from the history the fake was asked for.</summary>
        public List<(long Id, int UserId, int AccountId)> Archives { get; } = [];

        /// <summary>Gets the favorite changes the service asked for.</summary>
        public List<(AIChatFavoriteDTO Input, int UserId, int AccountId)> Favorites { get; } = [];

        /// <summary>Gets the ratings the fake was asked to save.</summary>
        public List<(AIChatFeedbackDTO Input, int UserId, int AccountId)> Feedback { get; } = [];

        /// <summary>Gets or sets how many rows the changes of the history and feedback reach: 1, or 0 for a conversation or answer that is not the user's.</summary>
        public int ChangeAffected { get; set; } = 1;

        /// <summary>Gets or sets the rating the user had before a save of feedback (0 none, 1 up, 2 down).</summary>
        public int PreviousRating { get; set; }

        /// <summary>Gets or sets the question behind a rated answer the read returns; null means the answer is not the user's or no user message comes before it.</summary>
        public AIChatRatedQuestionResult? RatedQuestion { get; set; }

        /// <summary>Gets the rated answers the service asked the question of (message, user, account).</summary>
        public List<(long MessageId, int UserId, int AccountId)> RatedQuestionReads { get; } = [];

        /// <summary>
        /// Records the read and answers with <see cref="RatedQuestion"/>.
        /// </summary>
        /// <param name="messageId">The rated answer.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The configured question, or null.</returns>
        public Task<AIChatRatedQuestionResult?> GetRatedQuestionAsync(long messageId, int userId, int accountId)
        {
            Check();
            RatedQuestionReads.Add((messageId, userId, accountId));
            return Task.FromResult(RatedQuestion);
        }

        /// <summary>
        /// Records the rename and answers with <see cref="ChangeAffected"/>.
        /// </summary>
        /// <param name="input">The conversation and its new title.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIChatAffectedResult> RenameConversationAsync(AIChatRenameDTO input, int userId, int accountId)
        {
            Check();
            Renames.Add((input, userId, accountId));
            return Task.FromResult(new AIChatAffectedResult { Affected = ChangeAffected });
        }

        /// <summary>
        /// Records the favorite change and answers with <see cref="ChangeAffected"/>.
        /// </summary>
        /// <param name="input">The conversation and the new state.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIChatAffectedResult> SetConversationFavoriteAsync(AIChatFavoriteDTO input, int userId, int accountId)
        {
            Check();
            Favorites.Add((input, userId, accountId));
            return Task.FromResult(new AIChatAffectedResult { Affected = ChangeAffected });
        }

        /// <summary>
        /// Records the removal and answers with <see cref="ChangeAffected"/>.
        /// </summary>
        /// <param name="key">The conversation.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIChatAffectedResult> ArchiveConversationAsync(AIChatConversationKeyDTO key, int userId, int accountId)
        {
            ArgumentNullException.ThrowIfNull(key);
            Check();
            Archives.Add((key.Id, userId, accountId));
            return Task.FromResult(new AIChatAffectedResult { Affected = ChangeAffected });
        }

        /// <summary>
        /// Records the rating and answers with <see cref="ChangeAffected"/>.
        /// </summary>
        /// <param name="input">The answer, the rating and the reason.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIChatAffectedResult> SaveMessageFeedbackAsync(AIChatFeedbackDTO input, int userId, int accountId)
        {
            Check();
            Feedback.Add((input, userId, accountId));
            return Task.FromResult(new AIChatAffectedResult { Affected = ChangeAffected, PreviousRating = PreviousRating });
        }

        /// <summary>Gets the security events the chat recorded.</summary>
        public List<AISecurityEventAddDTO> SecurityEvents { get; } = [];

        /// <summary>Gets or sets a value indicating whether recording a security event throws.</summary>
        public bool SecurityEventThrows { get; set; }

        /// <summary>
        /// Remembers the security event, or throws when <see cref="SecurityEventThrows"/> is set.
        /// </summary>
        /// <param name="input">The event.</param>
        /// <returns>A new event identifier.</returns>
        public Task<AISecurityEventAddResult> AddSecurityEventAsync(AISecurityEventAddDTO input)
        {
            SecurityEvents.Add(input);
            return SecurityEventThrows ? throw new InvalidOperationException("fake failure") : Task.FromResult(new AISecurityEventAddResult { Id = SecurityEvents.Count });
        }

        /// <summary>Gets or sets the page packs by (portal, route): when set, only a page of the asked portal is found (as the database does); when null every request gets <see cref="Page"/>.</summary>
        public Dictionary<(string Portal, string Route), AIChatKnowledgeResult>? PortalPages { get; set; }

        /// <summary>Gets or sets the published routes by portal: when set, only the routes of the asked portal are returned; when null every request gets <see cref="Routes"/>.</summary>
        public Dictionary<string, List<string>>? PortalRoutes { get; set; }

        /// <summary>Gets the portal codes the published routes were read for.</summary>
        public List<string> RouteRequests { get; } = [];

        /// <summary>Gets or sets the models the user can pick.</summary>
        public List<AIChatModelResult> ChatModels { get; set; } = [new AIChatModelResult { Id = 3, DisplayName = "Small model", SizeTier = 1, IsDefault = true }];

        /// <summary>Gets the model list requests received (the account and the key).</summary>
        public List<int> ModelListRequests { get; } = [];

        /// <summary>
        /// Returns the configured models.
        /// </summary>
        /// <param name="accountId">The account.</param>
        /// <returns>The configured models.</returns>
        public Task<List<AIChatModelResult>> GetChatModelListAsync(int accountId)
        {
            Check();
            ModelListRequests.Add(accountId);
            return Task.FromResult(ChatModels);
        }
    }

    /// <summary>
    /// A fake IAIModelCallRepository: configured answers, recorded usage rows and key status changes.
    /// </summary>
    public sealed class FakeAIModelCallRepository: IAIModelCallRepository
    {
        /// <summary>Gets or sets the answer of the account access check.</summary>
        public AIChatAccessResult? AccountAccess { get; set; } = ChatTestData.OkAccess();

        /// <summary>Gets or sets the key read for use; null means no such key.</summary>
        public AIChatKeyUseResult? Key { get; set; } = ChatTestData.ClientKey([1, 2, 3]);

        /// <summary>Gets or sets the model of a key test; null means none.</summary>
        public AIKeyTestModelResult? Model { get; set; } = new() { ModelId = 3, ModelCode = "model-from-the-database" };

        /// <summary>Gets or sets a value indicating whether the usage record throws.</summary>
        public bool UsageThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether the other calls throw.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the usage rows recorded.</summary>
        public List<AIChatUsageDTO> Usage { get; } = [];

        /// <summary>Gets the key status changes.</summary>
        public List<AIKeyTestStatusDTO> StatusChanges { get; } = [];

        /// <summary>
        /// Returns the configured account access.
        /// </summary>
        /// <param name="accountId">The account.</param>
        /// <returns>The access.</returns>
        public Task<AIChatAccessResult?> ResolveAccountAccessAsync(int accountId)
        {
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }

            return Task.FromResult(AccountAccess);
        }

        /// <summary>
        /// Returns the configured key.
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <returns>The key.</returns>
        public Task<AIChatKeyUseResult?> GetKeyForUseAsync(int keyId)
        {
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }

            return Task.FromResult(Key);
        }

        /// <summary>
        /// Returns the configured model.
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <param name="providerId">The provider.</param>
        /// <returns>The model.</returns>
        public Task<AIKeyTestModelResult?> GetKeyTestModelAsync(int keyId, int providerId)
        {
            return Task.FromResult(Model);
        }

        /// <summary>
        /// Records one usage row.
        /// </summary>
        /// <param name="input">The call.</param>
        /// <returns>A saved row with 1000 weighted tokens.</returns>
        public Task<AIChatUsageSavedResult?> RecordUsageAsync(AIChatUsageDTO input)
        {
            if (UsageThrows)
            {
                throw new InvalidOperationException("fake failure");
            }

            Usage.Add(input);
            return Task.FromResult<AIChatUsageSavedResult?>(new AIChatUsageSavedResult { RequestId = Usage.Count, WeightedTokens = 1000 });
        }

        /// <summary>
        /// Records a key status change.
        /// </summary>
        /// <param name="input">The change.</param>
        /// <returns>One row affected.</returns>
        public Task<AIRowsAffectedResult> SetKeyTestStatusAsync(AIKeyTestStatusDTO input)
        {
            StatusChanges.Add(input);
            return Task.FromResult(new AIRowsAffectedResult { RowsAffected = 1 });
        }
    }

    /// <summary>
    /// A fake IAIModelCallService: it records the requests and answers with a configured response.
    /// </summary>
    public sealed class FakeAIModelCallService: IAIModelCallService
    {
        /// <summary>Gets or sets the answer.</summary>
        public AIAdapterResponse Response { get; set; } = ChatTestData.Answer("To add a family open /families and choose Add.");

        /// <summary>Gets the requests received.</summary>
        public List<AIModelCallRequest> Requests { get; } = [];

        /// <summary>
        /// Records the request and returns the configured answer.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The answer.</returns>
        public Task<AIAdapterResponse> CallAsync(AIModelCallRequest request)
        {
            Requests.Add(request);
            return Task.FromResult(Response);
        }
    }

    /// <summary>
    /// A fake adapter of one provider kind: it records the request and answers with a configured response.
    /// </summary>
    /// <param name="kind">The provider kind it serves.</param>
    public sealed class FakeAIProviderAdapter(int kind): IAIProviderAdapter
    {
        /// <summary>Gets the provider kind.</summary>
        public int Kind { get; } = kind;

        /// <summary>Gets or sets the answer.</summary>
        public AIAdapterResponse Response { get; set; } = ChatTestData.Answer("ok");

        /// <summary>Gets the requests received.</summary>
        public List<AIAdapterRequest> Requests { get; } = [];

        /// <summary>
        /// Records the request and returns the configured answer.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The answer.</returns>
        public Task<AIAdapterResponse> SendAsync(AIAdapterRequest request)
        {
            Requests.Add(request);
            return Task.FromResult(Response);
        }
    }

    /// <summary>
    /// A fake platform key provider: a dictionary of values by name.
    /// </summary>
    public sealed class FakePlatformKeys: IAIPlatformKeyProvider
    {
        /// <summary>Gets the key values by name.</summary>
        public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets a key by name.
        /// </summary>
        /// <param name="keyRef">The name.</param>
        /// <returns>The key, or null.</returns>
        public string? GetKey(string keyRef)
        {
            return Values.TryGetValue(keyRef, out string? value) ? value : null;
        }
    }

    /// <summary>
    /// A fake host resolver with a configured list of addresses.
    /// </summary>
    public sealed class FakeHostResolver: IAIHostResolver
    {
        /// <summary>Gets or sets the addresses every host resolves to.</summary>
        public List<IPAddress> Addresses { get; set; } = [IPAddress.Parse("93.184.216.34")];

        /// <summary>Gets the hosts that were resolved.</summary>
        public List<string> Hosts { get; } = [];

        /// <summary>
        /// Returns the configured addresses.
        /// </summary>
        /// <param name="host">The host.</param>
        /// <returns>The addresses.</returns>
        public Task<IReadOnlyList<IPAddress>> ResolveAsync(string host)
        {
            Hosts.Add(host);
            return Task.FromResult<IReadOnlyList<IPAddress>>(Addresses);
        }
    }

    /// <summary>
    /// An HTTP handler that answers with a configured status and body and records the requests (with their body text), so an adapter is tested with no network.
    /// </summary>
    public sealed class StubHttpMessageHandler: HttpMessageHandler
    {
        /// <summary>Gets or sets the status of the answer.</summary>
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        /// <summary>Gets or sets the body of the answer.</summary>
        public string Body { get; set; } = "{}";

        /// <summary>Gets or sets a factory of the answer body; when set it is used instead of Body (for example a chunked stream with no length).</summary>
        public Func<HttpContent>? ContentFactory { get; set; }

        /// <summary>Gets or sets the exception to throw instead of answering.</summary>
        public Exception? Throw { get; set; }

        /// <summary>Gets the requests received.</summary>
        public List<HttpRequestMessage> Requests { get; } = [];

        /// <summary>Gets the body texts of the requests received.</summary>
        public List<string> RequestBodies { get; } = [];

        /// <summary>
        /// Records the request and answers.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The configured answer.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            Requests.Add(request);
            RequestBodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            if (Throw is not null)
            {
                throw Throw;
            }

            return new HttpResponseMessage(Status) { Content = ContentFactory is null ? new StringContent(Body, Encoding.UTF8, "application/json") : ContentFactory() };
        }
    }

    /// <summary>
    /// A read-only stream that hands out its bytes a few at a time, cannot seek and has no length, like a chunked HTTP answer; it counts the bytes it served, so a test can tell that a reader stopped early.
    /// </summary>
    /// <param name="data">The bytes of the answer.</param>
    /// <param name="chunkBytes">The most bytes one read returns.</param>
    public sealed class ChunkedStream(byte[] data, int chunkBytes): Stream
    {
        /// <summary>Gets the number of bytes handed out so far.</summary>
        public int BytesServed { get; private set; }

        /// <summary>Gets a value indicating whether the stream can be read: true.</summary>
        public override bool CanRead => true;

        /// <summary>Gets a value indicating whether the stream can seek: false, so an HTTP content has no length.</summary>
        public override bool CanSeek => false;

        /// <summary>Gets a value indicating whether the stream can be written: false.</summary>
        public override bool CanWrite => false;

        /// <summary>Gets the length: not supported.</summary>
        public override long Length => throw new NotSupportedException();

        /// <summary>Gets or sets the position: not supported.</summary>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>
        /// Does nothing: there is nothing to flush.
        /// </summary>
        public override void Flush()
        {
        }

        /// <summary>
        /// Reads at most chunkBytes bytes.
        /// </summary>
        /// <param name="buffer">The buffer to fill.</param>
        /// <param name="offset">Where in the buffer to start.</param>
        /// <param name="count">The most bytes to read.</param>
        /// <returns>The number of bytes read; 0 at the end.</returns>
        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = Math.Min(Math.Min(count, chunkBytes), data.Length - BytesServed);
            Array.Copy(data, BytesServed, buffer, offset, read);
            BytesServed += read;
            return read;
        }

        /// <summary>
        /// Seeking is not supported.
        /// </summary>
        /// <param name="offset">The offset.</param>
        /// <param name="origin">The origin.</param>
        /// <returns>Never returns.</returns>
        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Setting the length is not supported.
        /// </summary>
        /// <param name="value">The length.</param>
        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Writing is not supported.
        /// </summary>
        /// <param name="buffer">The buffer.</param>
        /// <param name="offset">The offset.</param>
        /// <param name="count">The count.</param>
        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// An IHttpClientFactory that always returns a client on one stub handler.
    /// </summary>
    /// <param name="handler">The handler the clients use.</param>
    public sealed class StubHttpClientFactory(StubHttpMessageHandler handler): IHttpClientFactory
    {
        /// <summary>
        /// Creates a client on the stub handler.
        /// </summary>
        /// <param name="name">The client name.</param>
        /// <returns>The client.</returns>
        public HttpClient CreateClient(string name)
        {
            return new HttpClient(handler, disposeHandler: false);
        }
    }

    /// <summary>
    /// A time provider fixed at one instant.
    /// </summary>
    /// <param name="now">The instant.</param>
    public sealed class FixedTimeProvider(DateTimeOffset now): TimeProvider
    {
        /// <summary>
        /// Returns the fixed instant.
        /// </summary>
        /// <returns>The instant.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }

    /// <summary>
    /// Builders of the answers and rows the chat tests use.
    /// </summary>
    public static class ChatTestData
    {
        /// <summary>The platform name used in the tests.</summary>
        public const int DioceseId = 11;

        /// <summary>The parish used in the tests.</summary>
        public const int ParishId = 22;

        /// <summary>
        /// An access answer that lets the user chat: account 5, a client key 9, provider kind Anthropic, a model from the database.
        /// </summary>
        /// <returns>The access answer.</returns>
        public static AIChatAccessResult OkAccess()
        {
            return new AIChatAccessResult
            {
                ReasonCode = (int)AIAssistantReason.Ok,
                AccountId = 5,
                AccountDioceseId = DioceseId,
                AccountParishId = ParishId,
                AssistantName = "Maria",
                Greeting = "Hello",
                DefaultLanguage = "en",
                UserLanguage = null,
                Tone = "friendly",
                SupportContactTextEn = "Call the diocese office.",
                SupportContactTextEs = "Llame a la oficina de la diócesis.",
                CredentialId = 9,
                KeySource = AIKeyStatus.ClientSource,
                ProviderId = 1,
                ProviderCode = "anthropic",
                ProviderKind = AIProviderKind.Anthropic,
                ModelId = 3,
                ModelCode = "model-from-the-database",
                ModelDisplayName = "Small model",
                ModelSizeTier = 1,
                AllowedModelCount = 3
            };
        }

        /// <summary>
        /// A rules pack that holds every locked baseline rule.
        /// </summary>
        /// <returns>The pack.</returns>
        public static AIChatRulesPackResult Rules()
        {
            return new AIChatRulesPackResult
            {
                RuleCount = 9,
                PackText = string.Join('\n', AIChatRuleCode.Baseline.Select(code => $"R|L|{code}|deny|action|-|instruction")),
                LegendText = "Format: R|L or S|code|effect|subject|when|instruction.",
                ConfigVersion = 4
            };
        }

        /// <summary>
        /// A successful provider answer.
        /// </summary>
        /// <param name="text">The answer text.</param>
        /// <returns>The response.</returns>
        public static AIAdapterResponse Answer(string text)
        {
            return new AIAdapterResponse { Succeeded = true, Text = text, InputTokens = 120, OutputTokens = 30, CacheReadTokens = 400, CacheWriteTokens = 50, LatencyMs = 250 };
        }

        /// <summary>
        /// A failed provider answer.
        /// </summary>
        /// <param name="error">The error.</param>
        /// <returns>The response.</returns>
        public static AIAdapterResponse Failure(AIAdapterError error)
        {
            return new AIAdapterResponse { Succeeded = false, Error = error };
        }

        /// <summary>
        /// A client key row with the given cipher bytes.
        /// </summary>
        /// <param name="cipher">The cipher bytes.</param>
        /// <returns>The key row.</returns>
        public static AIChatKeyUseResult ClientKey(byte[] cipher)
        {
            return new AIChatKeyUseResult { Id = 9, AccountId = 5, ProviderId = 1, ProviderCode = "anthropic", ProviderKind = AIProviderKind.Anthropic, Source = AIKeyStatus.ClientSource, CipherText = cipher, Status = AIKeyStatus.Active };
        }

        /// <summary>
        /// The owner binding of the key row of <see cref="ClientKey"/> (account 5, provider 1, no stored master key identifier, which means the current master key).
        /// </summary>
        /// <returns>The binding.</returns>
        public static AIKeyBinding Binding()
        {
            return new AIKeyBinding { AccountId = 5, ProviderId = 1 };
        }

        /// <summary>
        /// A signed-in portal user of a parish.
        /// </summary>
        /// <returns>The user context.</returns>
        public static UserContextData ParishUser()
        {
            return new UserContextData { UserId = 31, DioceseId = DioceseId, ParishId = ParishId, RoleId = 2, Portal = AIChatLimits.ParishPortal };
        }

        /// <summary>
        /// A signed-in diocese-level portal user (no parish).
        /// </summary>
        /// <returns>The user context.</returns>
        public static UserContextData DioceseUser()
        {
            return new UserContextData { UserId = 32, DioceseId = DioceseId, ParishId = 0, RoleId = 2, Portal = AIChatLimits.DiocesePortal };
        }
    }
}
