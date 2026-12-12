namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake of the action service for the chat tests: it offers what the test sets, records the proposals and returns the card the test sets.
    /// </summary>
    public sealed class FakeActionService: IAIActionService
    {
        /// <summary>Gets or sets what is offered to the user (nothing by default).</summary>
        public AIActionOffer Offer { get; set; } = new();

        /// <summary>Gets or sets the cards a conversation read returns.</summary>
        public List<AIActionCardResult> Cards { get; set; } = [];

        /// <summary>Gets or sets the card a stored proposal returns; null makes the store fail.</summary>
        public AIActionCardResult? ProposalCard { get; set; } = new() { Id = 77, Title = "New Announcement: Welcome", Status = AIActionLimits.StatusPending, Rows = [new AIActionCardRowResult { Label = "Announcement Title", Value = "Welcome" }] };

        /// <summary>Gets the portals asked for offered actions.</summary>
        public List<string> OfferedRequests { get; } = [];

        /// <summary>Gets the proposals stored.</summary>
        public List<AIActionProposalRequest> Proposals { get; } = [];

        /// <summary>
        /// Records the call and returns the configured offer.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The offer.</returns>
        public Task<AIActionOffer> GetOfferedActionsAsync(string portal)
        {
            OfferedRequests.Add(portal);
            return Task.FromResult(Offer);
        }

        /// <summary>Gets or sets the access notice the chat gets (null = none, the default).</summary>
        public string? AccessNotice { get; set; }

        /// <summary>Gets the messages asked about for an access notice.</summary>
        public List<string> NoticeRequests { get; } = [];

        /// <summary>
        /// Records the message and returns the configured notice.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="message">The message.</param>
        /// <param name="language">The language.</param>
        /// <returns>The notice, or null.</returns>
        public Task<string?> GetAccessNoticeAsync(string portal, string message, string language)
        {
            NoticeRequests.Add(message);
            return Task.FromResult(AccessNotice);
        }

        /// <summary>Gets or sets the form the chat opens for a short "add a new ..." request (null = none, the default).</summary>
        public AIActionFormResult? OpenForm { get; set; }

        /// <summary>Gets the messages asked about for a form.</summary>
        public List<string> FormRequests { get; } = [];

        /// <summary>
        /// Records the message and returns the configured form.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="message">The message.</param>
        /// <returns>The form, or null.</returns>
        public Task<AIActionFormResult?> GetFormOpenAsync(string portal, string message)
        {
            FormRequests.Add(message);
            return Task.FromResult(OpenForm);
        }

        /// <summary>Gets or sets the how-to offer the chat gets (null = none, the default).</summary>
        public AIHowToOffer? HowToOffer { get; set; }

        /// <summary>Gets the messages asked about for a how-to offer.</summary>
        public List<string> HowToRequests { get; } = [];

        /// <summary>
        /// Records the message and returns the configured how-to offer.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="message">The message.</param>
        /// <returns>The offer, or null.</returns>
        public Task<AIHowToOffer?> GetHowToOfferAsync(string portal, string message)
        {
            HowToRequests.Add(message);
            return Task.FromResult(HowToOffer);
        }

        /// <summary>
        /// Returns the configured cards.
        /// </summary>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The cards.</returns>
        public Task<List<AIActionCardResult>> GetCardsAsync(long conversationId, int accountId)
        {
            return Task.FromResult(Cards);
        }

        /// <summary>
        /// Records the proposal and returns the configured card.
        /// </summary>
        /// <param name="request">The proposal.</param>
        /// <returns>The card.</returns>
        public Task<AIActionCardResult?> CreateProposalAsync(AIActionProposalRequest request)
        {
            Proposals.Add(request);
            return Task.FromResult(ProposalCard);
        }

        /// <summary>
        /// Not used by the chat tests.
        /// </summary>
        /// <param name="key">The card.</param>
        /// <returns>A success result.</returns>
        public Task<ResultArgs> ApproveAIChatActionAsync(AIChatActionKeyDTO key)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>
        /// Not used by the chat tests.
        /// </summary>
        /// <param name="key">The card.</param>
        /// <returns>A success result.</returns>
        public Task<ResultArgs> RejectAIChatActionAsync(AIChatActionKeyDTO key)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>
        /// Not used by the chat tests.
        /// </summary>
        /// <returns>A success result.</returns>
        public Task<ResultArgs> GetAIChatActionFormListAsync()
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>
        /// Not used by the chat tests.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>A success result.</returns>
        public Task<ResultArgs> PrepareAIChatActionAsync(AIChatActionPrepareDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }
    }

    /// <summary>
    /// A fake of the resolve step for the loop tests: it passes the request through unchanged unless the test sets what to return.
    /// </summary>
    public sealed class FakeActionResolver: IAIActionResolver
    {
        /// <summary>Gets or sets what the resolver answers for a request; null passes the request through resolved.</summary>
        public Func<AIActionRequest, AIActionResolveResult>? Answer { get; set; }

        /// <summary>Gets the requests it was asked to resolve.</summary>
        public List<AIActionRequest> Requests { get; } = [];

        /// <summary>
        /// Records the request and answers.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured answer, or the request itself.</returns>
        public Task<AIActionResolveResult> ResolveAsync(AIActionRequest request, string portal)
        {
            Requests.Add(request);
            return Task.FromResult(Answer is null ? new AIActionResolveResult { Request = request } : Answer(request));
        }
    }

    /// <summary>
    /// An in-memory repository that follows the contract of AIAssistant.usp_PendingAction_Manage (script 078): the owner predicate, one waiting proposal per conversation, the conditional claim that moves a proposal to
    /// Executing once, and the completion, rejection and expiry rules.
    /// </summary>
    public sealed class FakeAIActionRepository: IAIActionRepository
    {
        /// <summary>Gets or sets the features the user's role may write.</summary>
        public List<int> WritableFeatures { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the rights read throws.</summary>
        public bool RightsThrow { get; set; }

        /// <summary>Gets or sets a value indicating whether the store throws.</summary>
        public bool AddThrows { get; set; }

        /// <summary>Gets the rights requests.</summary>
        public List<AIActionRightsDTO> RightsRequests { get; } = [];

        /// <summary>Gets the stored proposals.</summary>
        public List<AIPendingActionResult> Rows { get; } = [];

        /// <summary>Gets the owners of the stored proposals by id (user, account).</summary>
        public Dictionary<long, (int UserId, int AccountId)> Owners { get; } = [];

        /// <summary>Gets the number of expire sweeps.</summary>
        public int Sweeps { get; private set; }

        /// <summary>Gets the number of claims that moved a proposal.</summary>
        public int Claims { get; private set; }

        /// <summary>
        /// Returns the configured writable features.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>The features.</returns>
        public Task<List<int>> GetActionWritableFeatureListAsync(AIActionRightsDTO input)
        {
            RightsRequests.Add(input);
            return RightsThrow ? throw new InvalidOperationException("rights") : Task.FromResult(WritableFeatures);
        }

        /// <summary>
        /// Returns one proposal of the owner (an expired Pending one is Expired first).
        /// </summary>
        /// <param name="input">The proposal and its owner.</param>
        /// <returns>The proposal or null.</returns>
        public Task<AIPendingActionResult?> GetPendingActionAsync(AIPendingActionKeyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var row = Find(input.Id, input.UserId, input.AccountId);
            if (row is not null)
            {
                ExpireIfDue(row);
            }

            return Task.FromResult(row);
        }

        /// <summary>
        /// Returns the proposals of a conversation of the owner.
        /// </summary>
        /// <param name="input">The conversation and its owner.</param>
        /// <returns>The proposals.</returns>
        public Task<List<AIPendingActionResult>> GetPendingActionListAsync(AIPendingActionListDTO input)
        {
            var rows = Rows.Where(row => row.ConversationId == input.ConversationId && Owners[row.Id] == (input.UserId, input.AccountId)).ToList();
            rows.ForEach(ExpireIfDue);
            return Task.FromResult(rows);
        }

        /// <summary>
        /// Stores a proposal and expires the other waiting proposals of the conversation.
        /// </summary>
        /// <param name="input">The proposal.</param>
        /// <returns>The stored proposal.</returns>
        public Task<AIPendingActionResult?> AddPendingActionAsync(AIPendingActionCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            if (AddThrows)
            {
                throw new InvalidOperationException("store");
            }

            foreach (var other in Rows.Where(row => row.ConversationId == input.ConversationId && row.Status == AIActionLimits.StatusPending))
            {
                other.Status = AIActionLimits.StatusExpired;
            }

            var row = new AIPendingActionResult
            {
                Id = Rows.Count + 1,
                ConversationId = input.ConversationId,
                MessageId = input.MessageId,
                PortalCode = input.PortalCode,
                ActionCode = input.ActionCode,
                Title = input.Title,
                PayloadJson = input.PayloadJson,
                PayloadHash = input.PayloadHash,
                Status = AIActionLimits.StatusPending,
                ExpiresAt = DateTime.UtcNow.AddMinutes(input.Minutes),
                CreatedAt = DateTime.UtcNow,
                Changed = true
            };
            Rows.Add(row);
            Owners[row.Id] = (input.UserId, input.AccountId);
            return Task.FromResult<AIPendingActionResult?>(row);
        }

        /// <summary>
        /// The conditional claim: Pending to Executing for the owner and portal while not expired; Changed is true only for the call that moved it.
        /// </summary>
        /// <param name="input">The proposal, its owner and the portal.</param>
        /// <returns>The proposal, or null when it is not the owner's or the portal's.</returns>
        public Task<AIPendingActionResult?> ClaimPendingActionAsync(AIPendingActionClaimDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var row = Find(input.Id, input.UserId, input.AccountId);
            if (row is null || row.PortalCode != input.PortalCode)
            {
                return Task.FromResult<AIPendingActionResult?>(null);
            }

            ExpireIfDue(row);
            bool moved = row.Status == AIActionLimits.StatusPending;
            if (moved)
            {
                row.Status = AIActionLimits.StatusExecuting;
                Claims++;
            }

            return Task.FromResult<AIPendingActionResult?>(Snapshot(row, moved));
        }

        /// <summary>
        /// Completes an Executing proposal as executed or failed.
        /// </summary>
        /// <param name="input">The outcome.</param>
        /// <returns>The proposal, or null when it is not the owner's.</returns>
        public Task<AIPendingActionResult?> CompletePendingActionAsync(AIPendingActionCompleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var row = Find(input.Id, input.UserId, input.AccountId);
            if (row is null)
            {
                return Task.FromResult<AIPendingActionResult?>(null);
            }

            bool moved = row.Status == AIActionLimits.StatusExecuting && input.Status is AIActionLimits.StatusExecuted or AIActionLimits.StatusFailed;
            if (moved)
            {
                row.Status = input.Status;
                row.HttpStatus = input.HttpStatus;
                row.ResultMessage = input.ResultMessage;
                row.ResultRef = input.ResultRef;
            }

            return Task.FromResult<AIPendingActionResult?>(Snapshot(row, moved));
        }

        /// <summary>
        /// Rejects a Pending proposal of the owner.
        /// </summary>
        /// <param name="input">The proposal and its owner.</param>
        /// <returns>The proposal, or null when it is not the owner's.</returns>
        public Task<AIPendingActionResult?> RejectPendingActionAsync(AIPendingActionKeyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var row = Find(input.Id, input.UserId, input.AccountId);
            if (row is null)
            {
                return Task.FromResult<AIPendingActionResult?>(null);
            }

            ExpireIfDue(row);
            bool moved = row.Status == AIActionLimits.StatusPending;
            if (moved)
            {
                row.Status = AIActionLimits.StatusRejected;
            }

            return Task.FromResult<AIPendingActionResult?>(Snapshot(row, moved));
        }

        /// <summary>
        /// Counts a sweep and closes the waiting proposals past their time.
        /// </summary>
        /// <returns>How many were closed.</returns>
        public Task<int> ExpirePendingActionsAsync()
        {
            Sweeps++;
            int closed = Rows.Count(row => row.Status == AIActionLimits.StatusPending && row.ExpiresAt <= DateTime.UtcNow);
            Rows.ForEach(ExpireIfDue);
            return Task.FromResult(closed);
        }

        /// <summary>
        /// Finds a proposal of an owner.
        /// </summary>
        /// <param name="id">The proposal.</param>
        /// <param name="userId">The user.</param>
        /// <param name="accountId">The account.</param>
        /// <returns>The proposal, or null.</returns>
        public AIPendingActionResult? Find(long id, int userId, int accountId)
        {
            return Rows.FirstOrDefault(row => row.Id == id && Owners[row.Id] == (userId, accountId));
        }

        /// <summary>
        /// Expires a Pending proposal past its time.
        /// </summary>
        /// <param name="row">The proposal.</param>
        public static void ExpireIfDue(AIPendingActionResult row)
        {
            ArgumentNullException.ThrowIfNull(row);
            if (row.Status == AIActionLimits.StatusPending && row.ExpiresAt <= DateTime.UtcNow)
            {
                row.Status = AIActionLimits.StatusExpired;
            }
        }

        /// <summary>
        /// Copies a proposal with the Changed flag of one call.
        /// </summary>
        /// <param name="row">The proposal.</param>
        /// <param name="changed">Whether the call moved it.</param>
        /// <returns>The copy.</returns>
        public static AIPendingActionResult Snapshot(AIPendingActionResult row, bool changed)
        {
            ArgumentNullException.ThrowIfNull(row);
            return new AIPendingActionResult
            {
                Id = row.Id,
                ConversationId = row.ConversationId,
                MessageId = row.MessageId,
                PortalCode = row.PortalCode,
                ActionCode = row.ActionCode,
                Title = row.Title,
                PayloadJson = row.PayloadJson,
                PayloadHash = row.PayloadHash,
                Status = row.Status,
                ExpiresAt = row.ExpiresAt,
                CreatedAt = row.CreatedAt,
                HttpStatus = row.HttpStatus,
                ResultMessage = row.ResultMessage,
                ResultRef = row.ResultRef,
                Changed = changed
            };
        }
    }

    /// <summary>
    /// A fake portal API client: it records what it was asked to send and answers what the test sets.
    /// </summary>
    public sealed class FakePortalApiClient: IAIPortalApiClient
    {
        /// <summary>Gets or sets what the portal answers.</summary>
        public AIPortalApiResponse Response { get; set; } = new() { Answered = true, HttpStatus = 201, Message = "Saved successfully.", NewId = "42" };

        /// <summary>Gets or sets a value indicating whether the client throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the requests sent.</summary>
        public List<AIPortalApiRequest> Requests { get; } = [];

        /// <summary>Gets or sets what a read answers, by the request (the route and the query); null means the portal gives no answer to a read.</summary>
        public Func<AIPortalApiRequest, AIPortalApiResponse>? Reader { get; set; }

        /// <summary>Gets the reads made (a GET), in order.</summary>
        public List<AIPortalApiRequest> Reads { get; } = [];

        /// <summary>
        /// Records the read and answers what the reader gives, turned into the expected shape the way the real client does.
        /// </summary>
        /// <typeparam name="T">The shape of the resultData.</typeparam>
        /// <param name="portal">The portal.</param>
        /// <param name="route">The route.</param>
        /// <param name="query">The query values.</param>
        /// <returns>The read response.</returns>
        public Task<AIPortalReadResponse<T>> GetAsync<T>(string portal, string route, IReadOnlyList<KeyValuePair<string, string>> query)
            where T : class
        {
            var request = new AIPortalApiRequest { Portal = portal, Route = route, Method = AIPortalApiMethod.Get, Query = query };
            Reads.Add(request);
            return Task.FromResult(AIPortalApiClient.ReadData<T>(Reader?.Invoke(request) ?? new AIPortalApiResponse()));
        }

        /// <summary>
        /// Records the request and answers.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The configured answer.</returns>
        public Task<AIPortalApiResponse> SendAsync(AIPortalApiRequest request)
        {
            Requests.Add(request);
            return Throws ? throw new InvalidOperationException("portal") : Task.FromResult(Response);
        }
    }

    /// <summary>
    /// A fake token provider that returns the token the test sets.
    /// </summary>
    public sealed class FakeUserTokenProvider: IAIUserTokenProvider
    {
        /// <summary>Gets or sets the bearer token of the "current request".</summary>
        public string? Token { get; set; } = "user-token-abc.def.ghi";

        /// <summary>
        /// Returns the token.
        /// </summary>
        /// <returns>The token.</returns>
        public string? GetBearerToken()
        {
            return Token;
        }
    }

    /// <summary>
    /// An HTTP handler that records every request it gets (method, address, headers and body) and answers with the response the test builds.
    /// </summary>
    public sealed class RecordingHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond): HttpMessageHandler
    {
        /// <summary>Gets the requests received.</summary>
        public List<RecordedRequest> Requests { get; } = [];

        /// <summary>
        /// Records the request and answers.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The response.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            Requests.Add(new RecordedRequest
            {
                Method = request.Method.Method,
                Address = request.RequestUri?.ToString() ?? string.Empty,
                Authorization = request.Headers.Authorization?.ToString(),
                Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)
            });
            return respond(request);
        }
    }

    /// <summary>
    /// What a <see cref="RecordingHttpHandler"/> saw.
    /// </summary>
    public sealed class RecordedRequest
    {
        /// <summary>Gets or sets the HTTP method.</summary>
        public string Method { get; set; } = string.Empty;

        /// <summary>Gets or sets the address.</summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>Gets or sets the Authorization header, or null.</summary>
        public string? Authorization { get; set; }

        /// <summary>Gets or sets the body text.</summary>
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// A client factory that always hands out a client over the same handler.
    /// </summary>
    public sealed class RecordingHttpClientFactory(HttpMessageHandler handler): IHttpClientFactory
    {
        /// <summary>Gets the names of the clients that were asked for.</summary>
        public List<string> Names { get; } = [];

        /// <summary>
        /// Creates a client over the handler (the handler is not disposed with the client).
        /// </summary>
        /// <param name="name">The client name.</param>
        /// <returns>The client.</returns>
        public HttpClient CreateClient(string name)
        {
            Names.Add(name);
            return new HttpClient(handler, disposeHandler: false);
        }
    }
}
