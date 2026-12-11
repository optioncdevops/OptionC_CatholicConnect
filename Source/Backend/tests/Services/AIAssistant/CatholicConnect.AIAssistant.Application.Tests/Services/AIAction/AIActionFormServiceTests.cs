namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the in-chat forms of <see cref="AIActionService"/>: which forms a role is shown, and that preparing a form is exactly as safe as a change the assistant prepares itself: the access check first, the right of the
    /// role on the page, the same rules for every value (returned against the field, with no card), the screen of the values, the user's own conversation, and nothing sent to a portal.
    /// </summary>
    public class AIActionFormServiceTests
    {
        private readonly FakeAIActionRepository _repository = new();
        private readonly FakeAIChatRepository _chat = new();
        private readonly FakePortalApiClient _portal = new();
        private readonly CapturingLogger<AIActionService> _logger = new();

        /// <summary>Starts every test with the access answer of a Diocese portal account (no parish).</summary>
        public AIActionFormServiceTests()
        {
            _chat.Access!.AccountParishId = null;
        }

        private AIActionService Service(AIChatSetting? setting = null, AIPortalApiSetting? portal = null, UserContextData? user = null)
        {
            return new AIActionService(_repository, _chat, _portal, user ?? ChatTestData.DioceseUser(), Options.Create(setting ?? new AIChatSetting { ActionsEnabled = true }), Options.Create(portal ?? new AIPortalApiSetting { DioceseBaseUrl = "https://diocese.test", ParishBaseUrl = "https://parish.test" }), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero)), _logger);
        }

        private static AIChatActionPrepareDTO Form(string code = "CreateAnnouncement", long? conversationId = null, string title = "Christmas Masses")
        {
            return new AIChatActionPrepareDTO { ActionCode = code, ConversationId = conversationId, Values = new Dictionary<string, string?> { ["title"] = title, ["postTo"] = "All", ["dateFrom"] = "2026-12-12", ["content"] = "Join us for Mass." } };
        }

        private static T Data<T>(ResultArgs result)
        {
            return Assert.IsType<T>(result.ResultData);
        }

        // ---- the list ----

        /// <summary>A role with the right on the page gets the form with its fields; the form of a page it may not write is named as not allowed, with the notice that says whom to ask. The rights read is one call.</summary>
        [Fact]
        public async Task GetFormList_WritablePage_IsAFormAndTheRestAreBlocked()
        {
            _repository.WritableFeatures = [5];

            var result = await Service().GetAIChatActionFormListAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var list = Data<AIActionFormListResult>(result);
            var form = Assert.Single(list.Forms);
            Assert.Equal("CreateAnnouncement", form.Code);
            Assert.Equal(["title", "postTo", "dateFrom", "dateTo", "content"], form.Fields.Select(field => field.Name));
            Assert.Contains("AddVicariate", list.NotAllowed.Select(item => item.Code));
            Assert.DoesNotContain("CreateAnnouncement", list.NotAllowed.Select(item => item.Code));
            Assert.Contains("Read/Write", list.AccessNotice, StringComparison.Ordinal);
            Assert.Single(_repository.RightsRequests);
        }

        /// <summary>The list never holds a form that needs the people lookups of the chat (a members field, a derived field).</summary>
        [Fact]
        public async Task GetFormList_OnlyActionsWithSingleValues()
        {
            _repository.WritableFeatures = [.. AIActionCatalog.FeatureIdsFor(AIChatLimits.DiocesePortal)];

            var list = Data<AIActionFormListResult>(await Service().GetAIChatActionFormListAsync());

            Assert.All(list.Forms, form => Assert.True(AIActionCatalog.Find(AIChatLimits.DiocesePortal, form.Code)!.HasForm()));
            Assert.DoesNotContain(list.Forms, form => form.Fields.Any(field => field.Type == (int)AIActionFieldType.Members));
            Assert.Empty(list.NotAllowed);
            Assert.Equal(string.Empty, list.AccessNotice);
        }

        /// <summary>A role that may write nothing sees no form but every form named as not allowed, so the chat can say whom to ask.</summary>
        [Fact]
        public async Task GetFormList_NoWritablePage_AllAreBlocked()
        {
            _repository.WritableFeatures = [];

            var list = Data<AIActionFormListResult>(await Service().GetAIChatActionFormListAsync());

            Assert.Empty(list.Forms);
            Assert.Contains("CreateAnnouncement", list.NotAllowed.Select(item => item.Code));
            Assert.NotEqual(string.Empty, list.AccessNotice);
        }

        /// <summary>With the setting off, or no portal address, or a failed rights read, both lists are empty (nothing is offered, the chat goes on) and a failed read is logged.</summary>
        [Fact]
        public async Task GetFormList_SettingOffNoAddressOrFailedRead_IsEmpty()
        {
            _repository.WritableFeatures = [5];

            Assert.Empty(Data<AIActionFormListResult>(await Service(new AIChatSetting { ActionsEnabled = false }).GetAIChatActionFormListAsync()).Forms);
            Assert.Empty(Data<AIActionFormListResult>(await Service(portal: new AIPortalApiSetting()).GetAIChatActionFormListAsync()).Forms);
            Assert.Empty(_repository.RightsRequests);

            _repository.RightsThrow = true;
            var failed = Data<AIActionFormListResult>(await Service().GetAIChatActionFormListAsync());

            Assert.Empty(failed.Forms);
            Assert.Empty(failed.NotAllowed);
            Assert.NotEmpty(_logger.Entries);
        }

        /// <summary>The access check of the chat runs first: an account that may not use the assistant gets 403 and no rights read; no user gets 401.</summary>
        [Fact]
        public async Task GetFormList_NoAccessOrNoUser_IsRefused()
        {
            _chat.Access!.ReasonCode = (int)AIAssistantReason.NoAccount;

            var refused = await Service().GetAIChatActionFormListAsync();
            var noUser = await Service(user: new UserContextData { UserId = 0 }).GetAIChatActionFormListAsync();

            Assert.Equal(ErrorCodes.Forbidden, refused.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, noUser.StatusCode);
            Assert.Empty(_repository.RightsRequests);
        }

        // ---- prepare ----

        /// <summary>A valid form stores a card of the user in a new conversation: two messages (the form with its title only and the standard answer), the card after them, and nothing is sent to the portal.</summary>
        [Fact]
        public async Task Prepare_ValidForm_StoresTheCardAndSendsNothing()
        {
            _repository.WritableFeatures = [5];

            var result = await Service().PrepareAIChatActionAsync(Form());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var prepared = Data<AIActionPrepareResult>(result);
            Assert.Empty(prepared.Errors);
            Assert.Equal(_chat.StartedId, prepared.ConversationId);
            Assert.Equal("I filled in the form: New Announcement.", prepared.UserText);
            Assert.Equal(AIActionTexts.PreparedEn, prepared.Reply);
            var card = Assert.IsType<AIActionCardResult>(prepared.Card);
            Assert.Equal("New Announcement: Christmas Masses", card.Title);
            Assert.Equal(AIActionLimits.StatusPending, card.Status);
            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole], _chat.Stored.Select(item => item.Role));
            Assert.DoesNotContain(_chat.Stored, item => item.Content.Contains("Christmas Masses", StringComparison.Ordinal));
            var row = Assert.Single(_repository.Rows);
            Assert.Equal("CreateAnnouncement", row.ActionCode);
            Assert.True(AIActionPayload.HashMatches(row.PayloadJson, row.PayloadHash));
            Assert.Empty(_portal.Requests);
            Assert.Equal("5", Assert.Single(_repository.RightsRequests).FeatureIds);
        }

        /// <summary>A form on a conversation the user owns is added to it, and no new conversation is started.</summary>
        [Fact]
        public async Task Prepare_OwnConversation_IsUsed()
        {
            _repository.WritableFeatures = [5];
            _chat.Conversation = new AIChatConversationResult { Id = 500, AccountId = 5 };

            var prepared = Data<AIActionPrepareResult>(await Service().PrepareAIChatActionAsync(Form(conversationId: 500)));

            Assert.Equal(500, prepared.ConversationId);
            Assert.Empty(_chat.Started);
            Assert.All(_chat.Stored, item => Assert.Equal(500, item.ConversationId));
        }

        /// <summary>A conversation that is not the user's answers 404 and stores nothing (the values are never used).</summary>
        [Fact]
        public async Task Prepare_ConversationNotTheUsers_IsNotFound()
        {
            _repository.WritableFeatures = [5];
            _chat.Conversation = null;

            var result = await Service().PrepareAIChatActionAsync(Form(conversationId: 999));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_chat.Stored);
            Assert.Empty(_repository.Rows);
        }

        /// <summary>A role with no Read/Write right on the page of the form gets 403 with the notice that names the page and whom to ask; nothing is stored. The right is read fresh, never taken from the request.</summary>
        [Fact]
        public async Task Prepare_NoRightOnThePage_IsForbiddenWithTheNotice()
        {
            _repository.WritableFeatures = [];

            var result = await Service().PrepareAIChatActionAsync(Form());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Contains("Read/Write", result.StatusMessage, StringComparison.Ordinal);
            Assert.Contains("Diocese administrator", result.StatusMessage, StringComparison.Ordinal);
            Assert.Empty(_chat.Stored);
            Assert.Empty(_repository.Rows);
        }

        /// <summary>A form that does not exist, or whose action has no form (a members action), answers 404 with no rights read.</summary>
        [Theory]
        [InlineData("DeleteEverything")]
        [InlineData("AddCommission")]
        [InlineData("")]
        public async Task Prepare_UnknownOrFormlessAction_IsNotFound(string code)
        {
            _repository.WritableFeatures = [5, 9, 19, 20, 21, 22];

            var result = await Service().PrepareAIChatActionAsync(Form(code));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(AIActionMessages.FormNotFound, result.StatusMessage);
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>Values that cannot be used come back against their field, in a sentence for the user, with no card and nothing stored (HTTP 200 so every field shows at once).</summary>
        [Fact]
        public async Task Prepare_InvalidValues_AreReturnedPerFieldWithNoCard()
        {
            _repository.WritableFeatures = [5];
            var form = Form(title: string.Empty);
            form.Values["dateFrom"] = "not a date";

            var result = await Service().PrepareAIChatActionAsync(form);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var prepared = Data<AIActionPrepareResult>(result);
            Assert.Null(prepared.Card);
            Assert.Equal(0, prepared.ConversationId);
            Assert.Equal("title", prepared.Errors[0].Field);
            Assert.Equal(AIActionMessages.FieldRequired, prepared.Errors[0].Message);
            Assert.Equal("dateFrom", prepared.Errors[1].Field);
            Assert.EndsWith(".", prepared.Errors[1].Message, StringComparison.Ordinal);
            Assert.Empty(_chat.Stored);
            Assert.Empty(_chat.Started);
            Assert.Empty(_repository.Rows);
        }

        /// <summary>A value the rule engine refuses (a secret) is returned as one error of the whole form with the standard refusal text; no card, nothing stored, and the value is not logged.</summary>
        [Fact]
        public async Task Prepare_ScreenedValue_IsRefusedAsAFormError()
        {
            _repository.WritableFeatures = [5];
            var form = Form();
            form.Values["content"] = "Our password: hunter2 and the card 4111 1111 1111 1111";

            var result = await Service().PrepareAIChatActionAsync(form);

            var prepared = Data<AIActionPrepareResult>(result);
            Assert.Null(prepared.Card);
            var error = Assert.Single(prepared.Errors);
            Assert.Equal(string.Empty, error.Field);
            Assert.NotEqual(string.Empty, error.Message);
            Assert.Empty(_chat.Stored);
            Assert.Empty(_repository.Rows);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("hunter2", StringComparison.Ordinal));
        }

        /// <summary>A form is refused when changes through the assistant are off or no portal address is set, as an approval is.</summary>
        [Fact]
        public async Task Prepare_SettingOffOrNoAddress_IsForbidden()
        {
            _repository.WritableFeatures = [5];

            var off = await Service(new AIChatSetting { ActionsEnabled = false }).PrepareAIChatActionAsync(Form());
            var noAddress = await Service(portal: new AIPortalApiSetting()).PrepareAIChatActionAsync(Form());

            Assert.Equal(ErrorCodes.Forbidden, off.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, noAddress.StatusCode);
            Assert.Equal(AIActionMessages.NotAvailable, off.StatusMessage);
            Assert.Empty(_repository.RightsRequests);
        }

        /// <summary>The access check of the chat runs first (an account that may not use the assistant gets 403 and nothing is read or stored); no user gets 401.</summary>
        [Fact]
        public async Task Prepare_NoAccessOrNoUser_IsRefused()
        {
            _repository.WritableFeatures = [5];
            _chat.Access!.ReasonCode = (int)AIAssistantReason.NoAccount;

            var refused = await Service().PrepareAIChatActionAsync(Form());
            var noUser = await Service(user: new UserContextData { UserId = 0 }).PrepareAIChatActionAsync(Form());

            Assert.Equal(ErrorCodes.Forbidden, refused.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, noUser.StatusCode);
            Assert.Empty(_repository.RightsRequests);
            Assert.Empty(_chat.Stored);
        }

        /// <summary>A card that cannot be stored is told to the user in a second message and the result holds no card.</summary>
        [Fact]
        public async Task Prepare_CardCannotBeStored_IsToldToTheUser()
        {
            _repository.WritableFeatures = [5];
            _repository.AddThrows = true;

            var prepared = Data<AIActionPrepareResult>(await Service().PrepareAIChatActionAsync(Form()));

            Assert.Null(prepared.Card);
            Assert.Equal(AIActionTexts.ProposalFailedEn, prepared.Reply);
            Assert.Equal(3, _chat.Stored.Count);
        }

        /// <summary>A failure anywhere answers the safe 500 text and is logged with the action code, never with a value.</summary>
        [Fact]
        public async Task Prepare_Failure_IsTheSafe500()
        {
            _repository.RightsThrow = true;

            var result = await Service().PrepareAIChatActionAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("Christmas Masses", StringComparison.Ordinal));
        }

        // ---- the sentences ----

        /// <summary>The problem lines written for the model become one sentence per field: the missing value says so plainly, and the order of two dates names the label of the other field.</summary>
        [Fact]
        public void BuildErrors_WritesASentencePerProblem()
        {
            var action = AIActionCatalog.Find(AIChatLimits.DiocesePortal, "CreateAnnouncement")!;

            var errors = AIActionForms.BuildErrors(action, ["title: required, missing", "title: too long (300 characters, at most 200)"]);

            Assert.Equal(("title", AIActionMessages.FieldRequired), (errors[0].Field, errors[0].Message));
            Assert.Equal("Too long (300 characters, at most 200).", errors[1].Message);
        }

        /// <summary>The message that records a form is in the language of the chat.</summary>
        [Fact]
        public void BuildFormText_FollowsTheLanguage()
        {
            var action = AIActionCatalog.Find(AIChatLimits.DiocesePortal, "CreateAnnouncement")!;

            Assert.Equal("I filled in the form: New Announcement.", AIActionForms.BuildFormText(action, "en"));
            Assert.Equal("Llené el formulario: New Announcement.", AIActionForms.BuildFormText(action, "es"));
        }
    }
}
