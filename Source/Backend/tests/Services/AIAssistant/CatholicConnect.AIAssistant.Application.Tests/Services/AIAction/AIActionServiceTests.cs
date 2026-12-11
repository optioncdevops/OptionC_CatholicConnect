namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIActionService"/>: which actions are offered, how a proposal is frozen, and the approve and reject decisions. The decisions are the safety core: an approval sends the frozen change at most once
    /// (a replay, a double click and parallel clicks send once), only for the user, account and portal the proposal belongs to, never after it expired or was decided, never when the stored payload no longer matches its hash or the
    /// catalog, with the portal's own status and message shown unchanged, and the user's own token (forwarded by the portal client) is the final authority.
    /// </summary>
    public class AIActionServiceTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private readonly FakeAIActionRepository _repository = new();
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionService> _logger = new();

        /// <summary>Starts every test with the access answer of a Diocese portal account (no parish).</summary>
        public AIActionServiceTests()
        {
            _chat.Access!.AccountParishId = null;
        }

        private AIActionService Service(AIChatSetting? setting = null, AIPortalApiSetting? portal = null, UserContextData? user = null, TimeProvider? time = null)
        {
            return new AIActionService(_repository, _chat, _portal, user ?? ChatTestData.DioceseUser(), Options.Create(setting ?? new AIChatSetting { ActionsEnabled = true }), Options.Create(portal ?? new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test", ParishBaseUrl = "https://parish.test" }), time ?? new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero)), _logger);
        }

        private static AIActionRequest AnnouncementRequest(string title = "Christmas Masses", string portal = AIChatLimits.DiocesePortal)
        {
            var action = AIActionCatalog.Find(portal, "CreateAnnouncement")!;
            var raw = new Dictionary<string, string?> { ["title"] = title, ["postTo"] = "All", ["dateFrom"] = "2026-12-12", ["content"] = "Join us for Mass." };
            var canonical = AIActionRouter.Canonicalize(action, raw, _today);
            Assert.Empty(canonical.Problems);
            return new AIActionRequest { Action = action, Fields = canonical.Values };
        }

        private async Task<AIActionCardResult> Propose(AIActionService service, AIActionRequest? request = null, string portal = AIChatLimits.DiocesePortal)
        {
            var card = await service.CreateProposalAsync(new AIActionProposalRequest { AccountId = 5, ConversationId = 500, MessageId = 8, Portal = portal, Request = request ?? AnnouncementRequest() });
            return Assert.IsType<AIActionCardResult>(card);
        }

        private AIChatConversationResult Conversation()
        {
            return new AIChatConversationResult { Id = 500, AccountId = 5 };
        }

        // ---- the offer ----

        /// <summary>With the setting off nothing is offered and the rights are never read.</summary>
        [Fact]
        public async Task GetOfferedActions_SettingOff_OffersNothingAndReadsNothing()
        {
            _repository.WritableFeatures = [5, 9];

            var offer = await Service(new AIChatSetting { ActionsEnabled = false }).GetOfferedActionsAsync(AIChatLimits.DiocesePortal);

            Assert.Empty(offer.Offered);
            Assert.Empty(offer.NotAllowed);
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>With no usable address for the portal API nothing is offered (a deployment that did not configure it has no actions), and the rights are not read.</summary>
        [Theory]
        [InlineData("")]
        [InlineData("not an address")]
        public async Task GetOfferedActions_NoPortalAddress_OffersNothing(string address)
        {
            _repository.WritableFeatures = [5, 9];

            var offer = await Service(portal: new AIPortalApiSetting { DioceseBaseUrl = address }).GetOfferedActionsAsync(AIChatLimits.DiocesePortal);

            Assert.Empty(offer.Offered);
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>The offer is the actions whose feature the role may write, the rest are named as not allowed, and the rights read carries the scope of the token and the features of the portal.</summary>
        [Fact]
        public async Task GetOfferedActions_WritableFeatures_AreOfferedAndTheRestAreNamed()
        {
            _repository.WritableFeatures = [5];

            var offer = await Service().GetOfferedActionsAsync(AIChatLimits.DiocesePortal);

            Assert.Equal(["CreateAnnouncement"], offer.Offered.Select(action => action.Code));
            Assert.Contains("AddVicariate", offer.NotAllowed.Select(action => action.Code));
            Assert.DoesNotContain("CreateAnnouncement", offer.NotAllowed.Select(action => action.Code));
            Assert.Equal(AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal).Count - 1, offer.NotAllowed.Count);
            var request = Assert.Single(_repository.RightsRequests);
            Assert.Equal(AIChatLimits.DiocesePortal, request.PortalCode);
            Assert.Equal((ChatTestData.DioceseId, 0, 32, 2, "5,9,11,12,19,20,21,22,41,51,59,60,61,62,71,72,73"), (request.DioceseId, request.ParishId, request.UserId, request.RoleId, request.FeatureIds));
        }

        /// <summary>A role that may write nothing, or only read, is offered nothing and the model is not told of any action.</summary>
        [Fact]
        public async Task GetOfferedActions_NoWritableFeature_OffersNothing()
        {
            _repository.WritableFeatures = [];

            var offer = await Service().GetOfferedActionsAsync(AIChatLimits.DiocesePortal);

            Assert.Empty(offer.Offered);
            Assert.Empty(offer.NotAllowed);
        }

        /// <summary>The Parish portal passes its parish and its own features.</summary>
        [Fact]
        public async Task GetOfferedActions_ParishPortal_PassesTheParish()
        {
            _repository.WritableFeatures = [21, 40];

            var offer = await Service(user: ChatTestData.ParishUser()).GetOfferedActionsAsync(AIChatLimits.ParishPortal);

            Assert.Equal(["CreateAnnouncement", "CreateCouncil"], offer.Offered.Select(action => action.Code));
            var request = Assert.Single(_repository.RightsRequests);
            Assert.Equal((AIChatLimits.ParishPortal, ChatTestData.ParishId, "20,21,34,40,42,43,44,60,62,63,87,91,92,106,114,115,116"), (request.PortalCode, request.ParishId, request.FeatureIds));
        }

        /// <summary>An incomplete token (no user, no role, no diocese, a parish user with no parish) and an unknown portal offer nothing and read nothing.</summary>
        [Fact]
        public async Task GetOfferedActions_IncompleteToken_OffersNothing()
        {
            _repository.WritableFeatures = [5, 9, 21];
            var noUser = new UserContextData { UserId = 0, DioceseId = 11, RoleId = 2, Portal = AIChatLimits.DiocesePortal };
            var noRole = new UserContextData { UserId = 32, DioceseId = 11, RoleId = 0, Portal = AIChatLimits.DiocesePortal };
            var noDiocese = new UserContextData { UserId = 32, DioceseId = 0, RoleId = 2, Portal = AIChatLimits.DiocesePortal };
            var noParish = new UserContextData { UserId = 31, DioceseId = 11, ParishId = 0, RoleId = 2, Portal = AIChatLimits.ParishPortal };

            Assert.Empty((await Service(user: noUser).GetOfferedActionsAsync(AIChatLimits.DiocesePortal)).Offered);
            Assert.Empty((await Service(user: noRole).GetOfferedActionsAsync(AIChatLimits.DiocesePortal)).Offered);
            Assert.Empty((await Service(user: noDiocese).GetOfferedActionsAsync(AIChatLimits.DiocesePortal)).Offered);
            Assert.Empty((await Service(user: noParish).GetOfferedActionsAsync(AIChatLimits.ParishPortal)).Offered);
            Assert.Empty((await Service().GetOfferedActionsAsync("event")).Offered);
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>A failed rights read offers nothing (it fails closed) and is logged without data.</summary>
        [Fact]
        public async Task GetOfferedActions_ReadFails_OffersNothingAndLogs()
        {
            _repository.RightsThrow = true;

            var offer = await Service().GetOfferedActionsAsync(AIChatLimits.DiocesePortal);

            Assert.Empty(offer.Offered);
            Assert.Contains(_logger.Entries, entry => entry.Contains("32", StringComparison.Ordinal));
        }

        // ---- the proposal ----

        /// <summary>A proposal is stored with the frozen canonical payload, its SHA-256, the title of the card, the message it follows and the approval time of the setting; nothing is sent to a portal.</summary>
        [Fact]
        public async Task CreateProposal_FreezesThePayloadAndSendsNothing()
        {
            var service = Service(new AIChatSetting { ActionsEnabled = true, ActionApprovalMinutes = 7 });
            _chat.Conversation = Conversation();

            var card = await Propose(service);

            var row = Assert.Single(_repository.Rows);
            Assert.Equal(AIActionLimits.StatusPending, row.Status);
            Assert.Equal("{\"fields\":{\"title\":\"Christmas Masses\",\"postTo\":\"All\",\"dateFrom\":\"2026-12-12\",\"content\":\"Join us for Mass.\"}}", row.PayloadJson);
            Assert.True(AIActionPayload.HashMatches(row.PayloadJson, row.PayloadHash));
            Assert.Equal((32, 5), _repository.Owners[row.Id]);
            Assert.Equal(8, row.MessageId);
            Assert.InRange((row.ExpiresAt - row.CreatedAt).TotalMinutes, 6.9, 7.1);
            Assert.Equal("New Announcement: Christmas Masses", card.Title);
            Assert.Equal(AIActionLimits.StatusPending, card.Status);
            Assert.Equal(["Announcement Title", "Post To", "Date From", "Announcement"], card.Rows.Select(item => item.Label));
            Assert.Empty(_portal.Requests);
            Assert.Equal(1, _repository.Sweeps);
        }

        /// <summary>A newer proposal of the conversation expires the older waiting one, so only one change waits.</summary>
        [Fact]
        public async Task CreateProposal_ASecondOneExpiresTheFirst()
        {
            var service = Service();

            await Propose(service);
            await Propose(service, AnnouncementRequest("Second"));

            Assert.Equal([AIActionLimits.StatusExpired, AIActionLimits.StatusPending], _repository.Rows.Select(row => row.Status));
        }

        /// <summary>A proposal that cannot be stored (not the user's conversation, or a failure) gives no card; a failure is logged.</summary>
        [Fact]
        public async Task CreateProposal_CannotBeStored_GivesNoCard()
        {
            var service = Service();
            _repository.AddThrows = true;

            var card = await service.CreateProposalAsync(new AIActionProposalRequest { AccountId = 5, ConversationId = 500, Portal = AIChatLimits.DiocesePortal, Request = AnnouncementRequest() });

            Assert.Null(card);
            Assert.Empty(_repository.Rows);
            Assert.NotEmpty(_logger.Entries);
        }

        // ---- approve ----

        /// <summary>Approving sends the frozen change once: the portal client gets the portal of the token, the fixed route of the catalog and the body built from the stored payload; the outcome is the portal's message unchanged, the new id, the status and a message in the conversation.</summary>
        [Fact]
        public async Task Approve_SendsTheFrozenChangeOnceAndRecordsTheOutcome()
        {
            var service = Service();
            var card = await Propose(service);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            var sent = Assert.Single(_portal.Requests);
            Assert.Equal(AIChatLimits.DiocesePortal, sent.Portal);
            Assert.Equal("api/v1/Announcement/SaveAnnouncement", sent.Route);
            var stored = AIActionPayload.ReadPayloadValues(_repository.Rows[0].PayloadJson)!;
            Assert.Equal(AIActionPayload.BuildBody(AIActionCatalog.Find(AIChatLimits.DiocesePortal, "CreateAnnouncement")!, stored), sent.Body);
            var final = Assert.IsType<AIActionCardResult>(result.ResultData);
            Assert.Equal((AIActionLimits.StatusExecuted, "Saved successfully.", 201, "42"), (final.Status, final.ResultMessage, final.HttpStatus, final.ResultRef));
            Assert.Equal(AIActionLimits.StatusExecuted, _repository.Rows[0].Status);
            var message = Assert.Single(_chat.Stored);
            Assert.Equal(("Approved - saved: Saved successfully.", AIChatLimits.AssistantRole, 500L, 32), (message.Content, message.Role, message.ConversationId, message.UserId));
        }

        /// <summary>The card the user approves and the body that is sent are built from the same stored values: every value of the card is in the body.</summary>
        [Fact]
        public async Task Approve_TheBodyCarriesEveryValueOfTheCard()
        {
            var service = Service();
            var card = await Propose(service, AnnouncementRequest("Parish picnic"));

            await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            using var body = JsonDocument.Parse(_portal.Requests[0].Body);
            Assert.Equal("Parish picnic", body.RootElement.GetProperty("title").GetString());
            Assert.Equal("Parish picnic", card.Rows.Single(row => row.Label == "Announcement Title").Value);
            Assert.Equal(card.Rows.Single(row => row.Label == "Date From").Value, body.RootElement.GetProperty("dateFrom").GetString());
            Assert.Equal(card.Rows.Single(row => row.Label == "Announcement").Value, body.RootElement.GetProperty("content").GetString());
        }

        /// <summary>The Spanish chat records the outcome in Spanish; the portal's message stays as the portal wrote it.</summary>
        [Fact]
        public async Task Approve_SpanishUser_RecordsTheOutcomeInSpanish()
        {
            _chat.Access!.UserLanguage = AIChatMessages.Spanish;
            var service = Service();
            var card = await Propose(service);

            await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal("Aprobado - guardado: Saved successfully.", Assert.Single(_chat.Stored).Content);
        }

        /// <summary>A second approval of the same card, a double click and parallel clicks send nothing more and report the stored outcome (the portal's message again).</summary>
        [Fact]
        public async Task Approve_ReplayAndParallelClicks_SendOnce()
        {
            var service = Service();
            var card = await Propose(service);

            var first = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var replay = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var clicks = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id })));

            Assert.Single(_portal.Requests);
            Assert.Equal(1, _repository.Claims);
            Assert.Equal((ErrorCodes.Success, "Saved successfully."), (replay.StatusCode, replay.StatusMessage));
            Assert.Equal(AIActionLimits.StatusExecuted, Assert.IsType<AIActionCardResult>(replay.ResultData).Status);
            Assert.All(clicks, click => Assert.Equal(ErrorCodes.Success, click.StatusCode));
            Assert.Equal(ErrorCodes.Success, first.StatusCode);
            Assert.Single(_chat.Stored);
        }

        /// <summary>Another user of the same account cannot approve the card: it is not found, nothing is sent, nothing is claimed.</summary>
        [Fact]
        public async Task Approve_AnotherUser_IsRefusedAndSendsNothing()
        {
            var owner = Service();
            var card = await Propose(owner);
            var other = Service(user: new UserContextData { UserId = 99, DioceseId = ChatTestData.DioceseId, ParishId = 0, RoleId = 2, Portal = AIChatLimits.DiocesePortal });

            var result = await other.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((ErrorCodes.NotFound, AIActionMessages.NotFound), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_portal.Requests);
            Assert.Equal(AIActionLimits.StatusPending, _repository.Rows[0].Status);
            Assert.Equal(0, _repository.Claims);
        }

        /// <summary>Another account (the access answer of another organization) cannot approve the card.</summary>
        [Fact]
        public async Task Approve_AnotherAccount_IsRefused()
        {
            var service = Service();
            var card = await Propose(service);
            _chat.Access!.AccountId = 6;

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>A card of the Parish portal cannot be approved on the Diocese portal (the claim is by portal), and nothing is sent.</summary>
        [Fact]
        public async Task Approve_CardOfAnotherPortal_IsRefused()
        {
            var parishService = Service(user: ChatTestData.ParishUser());
            _chat.Access!.AccountParishId = ChatTestData.ParishId;
            var parishCard = await Propose(parishService, AnnouncementRequest(portal: AIChatLimits.ParishPortal), AIChatLimits.ParishPortal);
            // the same user id and account, now signed in to the Diocese portal
            _repository.Owners[parishCard.Id] = (32, 5);
            _chat.Access.AccountParishId = null;

            var result = await Service().ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = parishCard.Id });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>An id that does not exist is not found.</summary>
        [Fact]
        public async Task Approve_UnknownId_IsNotFound()
        {
            var result = await Service().ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = 12345 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>An expired card is never sent: the answer says it expired, the card shows Expired and nothing is written.</summary>
        [Fact]
        public async Task Approve_ExpiredCard_IsRefusedAndNeverSent()
        {
            var service = Service();
            var card = await Propose(service);
            _repository.Rows[0].ExpiresAt = DateTime.UtcNow.AddMinutes(-1);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((ErrorCodes.UnprocessableEntity, AIActionMessages.Expired), (result.StatusCode, result.StatusMessage));
            Assert.Equal(AIActionLimits.StatusExpired, Assert.IsType<AIActionCardResult>(result.ResultData).Status);
            Assert.Empty(_portal.Requests);
            Assert.Empty(_chat.Stored);
        }

        /// <summary>A rejected card and a card that is being saved cannot be approved: nothing is sent.</summary>
        [Fact]
        public async Task Approve_RejectedOrRunningCard_IsRefused()
        {
            var service = Service();
            var rejected = await Propose(service);
            await service.RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = rejected.Id });
            var running = await Propose(service, AnnouncementRequest("Second"));
            _repository.Rows[1].Status = AIActionLimits.StatusExecuting;

            var afterReject = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = rejected.Id });
            var whileRunning = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = running.Id });

            Assert.Equal((ErrorCodes.Conflict, AIActionMessages.NotPending), (afterReject.StatusCode, afterReject.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, AIActionMessages.AlreadyRunning), (whileRunning.StatusCode, whileRunning.StatusMessage));
            Assert.Empty(_portal.Requests);
        }

        /// <summary>The portal's refusal is shown unchanged with its own status (409 here); the card is Failed with the code and the message, the history records it, and a replay reports the same without sending again.</summary>
        [Fact]
        public async Task Approve_PortalRefuses_ShowsTheApisMessageUnchanged()
        {
            _portal.Response = new AIPortalApiResponse { Answered = true, HttpStatus = 409, Message = "An announcement with this title already exists." };
            var service = Service();
            var card = await Propose(service);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var replay = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((ErrorCodes.Conflict, "An announcement with this title already exists."), (result.StatusCode, result.StatusMessage));
            var final = Assert.IsType<AIActionCardResult>(result.ResultData);
            Assert.Equal((AIActionLimits.StatusFailed, 409, "An announcement with this title already exists."), (final.Status, final.HttpStatus, final.ResultMessage));
            Assert.Null(final.ResultRef);
            Assert.Equal("Approved, but it was not saved: An announcement with this title already exists.", Assert.Single(_chat.Stored).Content);
            Assert.Equal((ErrorCodes.Conflict, "An announcement with this title already exists."), (replay.StatusCode, replay.StatusMessage));
            Assert.Single(_portal.Requests);
        }

        /// <summary>Each answer of the portal gives its mapped status and its own message: 401 and 403 are Forbidden (the portal's rights check is the final authority and never signs the user out), 400 and 422 Unprocessable, 500 Service Unavailable.</summary>
        /// <param name="httpStatus">The portal's status.</param>
        /// <param name="expected">The status this service answers with.</param>
        [Theory]
        [InlineData(400, 422)]
        [InlineData(401, 403)]
        [InlineData(403, 403)]
        [InlineData(404, 422)]
        [InlineData(422, 422)]
        [InlineData(500, 503)]
        [InlineData(503, 503)]
        public async Task Approve_PortalStatuses_AreMappedAndTheMessageIsTheApis(int httpStatus, int expected)
        {
            _portal.Response = new AIPortalApiResponse { Answered = true, HttpStatus = httpStatus, Message = "message of the API" };
            var service = Service();
            var card = await Propose(service);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((expected, "message of the API"), (result.StatusCode, result.StatusMessage));
            Assert.Equal(httpStatus, Assert.IsType<AIActionCardResult>(result.ResultData).HttpStatus);
        }

        /// <summary>A refusal with no message uses the standard "the portal refused" text, and an accepted change with no message the standard saved text.</summary>
        [Fact]
        public async Task Approve_AnswersWithoutAMessage_UseTheStandardTexts()
        {
            var service = Service();
            _portal.Response = new AIPortalApiResponse { Answered = true, HttpStatus = 422 };
            var refused = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = (await Propose(service)).Id });
            _portal.Response = new AIPortalApiResponse { Answered = true, HttpStatus = 200 };
            var saved = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = (await Propose(service, AnnouncementRequest("Second"))).Id });

            Assert.Equal(AIActionMessages.PortalRefused, refused.StatusMessage);
            Assert.Equal(AIActionMessages.PortalSaved, saved.StatusMessage);
        }

        /// <summary>A portal that gave no answer (no token, no address, a timeout, a refused connection) completes the card as Failed with the "check the page" text and a 503; the change is not sent again.</summary>
        [Fact]
        public async Task Approve_PortalDoesNotAnswer_IsFailedWithTheCheckThePageText()
        {
            _portal.Response = new AIPortalApiResponse();
            var service = Service();
            var card = await Propose(service);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var replay = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((AIAssistantErrorCodes.ServiceUnavailable, AIActionMessages.NotSent), (result.StatusCode, result.StatusMessage));
            var final = Assert.IsType<AIActionCardResult>(result.ResultData);
            Assert.Equal((AIActionLimits.StatusFailed, null), (final.Status, final.HttpStatus));
            Assert.Equal(AIAssistantErrorCodes.ServiceUnavailable, replay.StatusCode);
            Assert.Single(_portal.Requests);
        }

        /// <summary>A portal client that throws is handled like no answer: the card is completed as Failed (it never stays Executing) and nothing else is sent.</summary>
        [Fact]
        public async Task Approve_PortalClientThrows_IsCompletedAsFailed()
        {
            _portal.Throws = true;
            var service = Service();
            var card = await Propose(service);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(AIAssistantErrorCodes.ServiceUnavailable, result.StatusCode);
            Assert.Equal(AIActionLimits.StatusFailed, _repository.Rows[0].Status);
        }

        /// <summary>A payload changed after it was frozen (even by one letter) is not sent: the hash no longer matches, the card is Failed with the "no longer matches" text.</summary>
        [Fact]
        public async Task Approve_PayloadChangedAfterTheFreeze_IsNeverSent()
        {
            var service = Service();
            var card = await Propose(service);
            _repository.Rows[0].PayloadJson = _repository.Rows[0].PayloadJson.Replace("Christmas", "Christmaz", StringComparison.Ordinal);

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(AIActionMessages.PayloadChanged, result.StatusMessage);
            Assert.Equal(AIActionLimits.StatusFailed, _repository.Rows[0].Status);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>A payload that still matches its hash but no longer passes the catalog (an extra field, a value over its limit, an action that no longer exists, another portal's action) is never sent.</summary>
        [Fact]
        public async Task Approve_PayloadThatNoLongerPassesTheCatalog_IsNeverSent()
        {
            var service = Service();
            var extra = await Propose(service);
            var tooLong = await Propose(service, AnnouncementRequest("Second"));
            var gone = await Propose(service, AnnouncementRequest("Third"));
            var wrongPortal = await Propose(service, AnnouncementRequest("Fourth"));
            static void Refreeze(AIPendingActionResult row, string payload)
            {
                row.PayloadJson = payload;
                row.PayloadHash = AIActionPayload.ComputeHash(payload);
                row.Status = AIActionLimits.StatusPending;
            }

            Refreeze(_repository.Rows[0], "{\"fields\":{\"title\":\"x\",\"postTo\":\"All\",\"dateFrom\":\"2026-12-12\",\"content\":\"c\",\"createdBy\":\"5\"}}");
            Refreeze(_repository.Rows[1], $"{{\"fields\":{{\"title\":\"{new string('t', 201)}\",\"postTo\":\"All\",\"dateFrom\":\"2026-12-12\",\"content\":\"c\"}}}}");
            _repository.Rows[2].ActionCode = "DeleteAnnouncement";
            _repository.Rows[3].ActionCode = "AddVicariate";

            foreach (long id in new[] { extra.Id, tooLong.Id, gone.Id, wrongPortal.Id })
            {
                var row = _repository.Rows.Single(item => item.Id == id);
                row.Status = AIActionLimits.StatusPending;
                row.ExpiresAt = DateTime.UtcNow.AddMinutes(10);
                var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = id });

                Assert.Equal(AIActionMessages.PayloadChanged, result.StatusMessage);
            }

            Assert.Empty(_portal.Requests);
        }

        /// <summary>With the setting off, or no address for the portal, an old card cannot be approved: Forbidden with the "not available" text, no claim and no call.</summary>
        [Fact]
        public async Task Approve_ActionsSwitchedOffAfterTheProposal_IsRefused()
        {
            var card = await Propose(Service());

            var off = await Service(new AIChatSetting { ActionsEnabled = false }).ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var noAddress = await Service(portal: new AIPortalApiSetting()).ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((ErrorCodes.Forbidden, AIActionMessages.NotAvailable), (off.StatusCode, off.StatusMessage));
            Assert.Equal((ErrorCodes.Forbidden, AIActionMessages.NotAvailable), (noAddress.StatusCode, noAddress.StatusMessage));
            Assert.Equal(0, _repository.Claims);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>A request with no user is Unauthorized; a user who may not use the assistant is refused with the text of the reason; a token that is neither portal is refused. Nothing is claimed or sent.</summary>
        [Fact]
        public async Task Approve_AccessIsCheckedFirst()
        {
            var card = await Propose(Service());
            var noUser = Service(user: new UserContextData { UserId = 0 });
            _chat.Access!.ReasonCode = (int)AIAssistantReason.UserNotAllowed;
            var notAllowed = await Service().ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            _chat.Access = null;
            var noAccount = await Service().ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var wrongToken = await Service(user: new UserContextData { UserId = 32, DioceseId = 11, Portal = "event" }).ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(ErrorCodes.UnAuthorized, (await noUser.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id })).StatusCode);
            Assert.Equal((ErrorCodes.Forbidden, AIChatMessages.UserNotAllowedEn), (notAllowed.StatusCode, notAllowed.StatusMessage));
            Assert.Equal(ErrorCodes.Forbidden, noAccount.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, wrongToken.StatusCode);
            Assert.Equal(0, _repository.Claims);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>A user at the token limit may still approve a change they were already asked about (the approval costs no tokens).</summary>
        [Fact]
        public async Task Approve_UserAtTheTokenLimit_MayStillDecide()
        {
            var card = await Propose(Service());
            _chat.Access!.ReasonCode = (int)AIAssistantReason.LimitReached;

            var result = await Service().ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        /// <summary>A failure of the data store is a safe 500 (logged) and nothing is sent.</summary>
        [Fact]
        public async Task Approve_StoreFails_IsAnInternalServerError()
        {
            var card = await Propose(Service());
            _chat.Throws = true;

            var result = await Service().ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Empty(_portal.Requests);
            Assert.NotEmpty(_logger.Entries);
        }

        /// <summary>A failure to write the outcome message into the conversation never changes the outcome of the change (it was already saved).</summary>
        [Fact]
        public async Task Approve_OutcomeMessageCannotBeStored_StillReportsTheOutcome()
        {
            var service = Service();
            var card = await Propose(service);
            _chat.StoreThrows = true;

            var result = await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(AIActionLimits.StatusExecuted, _repository.Rows[0].Status);
            Assert.NotEmpty(_logger.Entries);
        }

        /// <summary>No log line of the approval holds the title, the text or any other value of the change.</summary>
        [Fact]
        public async Task Approve_LogsHoldNoValuesOfTheChange()
        {
            var service = Service();
            var card = await Propose(service, AnnouncementRequest("A very private title"));

            await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.NotEmpty(_logger.Entries);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("private", StringComparison.Ordinal) || entry.Contains("Join us", StringComparison.Ordinal));
        }

        // ---- reject ----

        /// <summary>Rejecting moves a waiting card to Rejected, sends nothing and records the rejection in the conversation; a second reject changes nothing and adds no message.</summary>
        [Fact]
        public async Task Reject_WaitingCard_IsRejectedOnceAndSendsNothing()
        {
            var service = Service();
            var card = await Propose(service);

            var result = await service.RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });
            var again = await service.RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id });

            Assert.Equal((ErrorCodes.Success, AIActionMessages.Rejected), (result.StatusCode, result.StatusMessage));
            Assert.Equal(AIActionLimits.StatusRejected, Assert.IsType<AIActionCardResult>(result.ResultData).Status);
            Assert.Equal(ErrorCodes.Success, again.StatusCode);
            Assert.Equal("Rejected. Nothing was saved.", Assert.Single(_chat.Stored).Content);
            Assert.Empty(_portal.Requests);
        }

        /// <summary>Only the owner can reject a card, on the portal of the card; an unknown id is not found.</summary>
        [Fact]
        public async Task Reject_AnotherUserOrUnknownId_IsNotFound()
        {
            var card = await Propose(Service());
            var other = Service(user: new UserContextData { UserId = 99, DioceseId = ChatTestData.DioceseId, ParishId = 0, RoleId = 2, Portal = AIChatLimits.DiocesePortal });

            Assert.Equal(ErrorCodes.NotFound, (await other.RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id })).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = 54321 })).StatusCode);
            Assert.Equal(AIActionLimits.StatusPending, _repository.Rows[0].Status);
        }

        /// <summary>A card that was already saved or failed cannot be rejected; an expired one is reported as expired.</summary>
        [Fact]
        public async Task Reject_DecidedOrExpiredCard_IsRefused()
        {
            var service = Service();
            var saved = await Propose(service);
            await service.ApproveAIChatActionAsync(new AIChatActionKeyDTO { Id = saved.Id });
            var late = await Propose(service, AnnouncementRequest("Second"));
            _repository.Rows[1].ExpiresAt = DateTime.UtcNow.AddMinutes(-1);

            var afterSave = await service.RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = saved.Id });
            var expired = await service.RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = late.Id });

            Assert.Equal((ErrorCodes.Conflict, AIActionMessages.NotPending), (afterSave.StatusCode, afterSave.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, AIActionMessages.Expired), (expired.StatusCode, expired.StatusMessage));
            Assert.Equal(AIActionLimits.StatusExecuted, _repository.Rows[0].Status);
        }

        /// <summary>A reject with no user is Unauthorized, a user who may not use the assistant is Forbidden, and a store failure is a safe 500.</summary>
        [Fact]
        public async Task Reject_AccessAndFailures_AreHandled()
        {
            var card = await Propose(Service());

            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(user: new UserContextData { UserId = 0 }).RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id })).StatusCode);
            _chat.Access!.ReasonCode = (int)AIAssistantReason.Disabled;
            Assert.Equal(ErrorCodes.Forbidden, (await Service().RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id })).StatusCode);
            _chat.Access = ChatTestData.OkAccess();
            _chat.Access.AccountParishId = null;
            _chat.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RejectAIChatActionAsync(new AIChatActionKeyDTO { Id = card.Id })).StatusCode);
            Assert.Equal(AIActionLimits.StatusPending, _repository.Rows[0].Status);
        }

        // ---- the cards of a conversation ----

        /// <summary>The cards of a conversation are the owner's, oldest first, each built from its payload; another user gets none; a failed read gives none and never throws.</summary>
        [Fact]
        public async Task GetCards_ReturnsTheOwnersCardsOldestFirst()
        {
            var service = Service();
            await Propose(service);
            await Propose(service, AnnouncementRequest("Second"));

            var cards = await service.GetCardsAsync(500, 5);
            var other = await Service(user: new UserContextData { UserId = 99, DioceseId = ChatTestData.DioceseId, Portal = AIChatLimits.DiocesePortal }).GetCardsAsync(500, 5);

            Assert.Equal(["New Announcement: Christmas Masses", "New Announcement: Second"], cards.Select(item => item.Title));
            Assert.Equal([AIActionLimits.StatusExpired, AIActionLimits.StatusPending], cards.Select(item => item.Status));
            Assert.All(cards, item => Assert.NotEmpty(item.Rows));
            Assert.Empty(other);
        }
    }
}
