namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the token savings in <see cref="AIChatService"/>: a question that matches an Active FAQ entry is answered from the database before any pack is read and before any model call (no model, key or
    /// budget is touched; the text is stored like a model answer; the usage and the statistic are recorded), a blocked or refused account, a stopped message and a conversation that is not the user's never reach
    /// the FAQ, a FAQ error or an entry of another language falls through to the model, a question that looks like it carries personal data is never answered from the FAQ, and a model answer records the statistic.
    /// The first group uses a fake of the FAQ side; the second wires the real FAQ side to fake repositories.
    /// </summary>
    public class AIChatServiceFaqTests
    {
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _modelCall = new();
        private readonly FakeAIFaqChatService _faqChat = new();
        private readonly FakeAIFaqRepository _faq = new();
        private readonly FakeAIQuestionRepository _questions = new();
        private readonly FakeAIFaqTenantNameService _names = new();
        private readonly CapturingLogger<AIChatService> _logger = new();
        private readonly CapturingLogger<AIFaqChatService> _faqLogger = new();

        private AIChatService Service(IAIFaqChatService? faqChat = null, AIChatSetting? setting = null)
        {
            var options = Options.Create(setting ?? new AIChatSetting());
            return new AIChatService(_repository, _calls, _modelCall, faqChat ?? _faqChat, ChatTestData.ParishUser(), options, new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), new FakeNavigationService(), _logger);
        }

        private AIFaqChatService RealFaqChat(AIChatSetting? setting = null)
        {
            var options = Options.Create(setting ?? new AIChatSetting());
            return new AIFaqChatService(_faq, _questions, _repository, new AIFaqScreeningService(_repository, _names, options), _names, ChatTestData.ParishUser(), options, _faqLogger);
        }

        private static AIChatMessageDTO Message(string text = "How do I add a family?", long? conversationId = null)
        {
            return new AIChatMessageDTO { Message = text, RoutePath = "/families", ConversationId = conversationId };
        }

        private static AIChatReplyResult Reply(ResultArgs result)
        {
            return Assert.IsType<AIChatReplyResult>(result.ResultData);
        }

        private static AIFaqChatAnswer FaqAnswer()
        {
            return new AIFaqChatAnswer { FaqId = 7, AnswerText = "Open Families and choose Add.", SavedTokens = 700 };
        }

        // ---- a FAQ answer ----

        /// <summary>
        /// A FAQ hit answers 200 with IsFromFaq, the staff text and a new conversation; no model, no usage row, no pack and no statistic of a model answer are touched; both messages are stored like a model answer
        /// and the hit is reported with the account, the conversation and the saved tokens.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FaqHit_AnswersWithNoModelCall()
        {
            _faqChat.Answer = FaqAnswer();

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal((ErrorCodes.Success, ErrorMessages.Success), (result.StatusCode, result.StatusMessage));
            var reply = Reply(result);
            Assert.Equal(("Open Families and choose Add.", true, false, false, 500L, "en"), (reply.Reply, reply.IsFromFaq, reply.IsBlocked, reply.IsRefused, reply.ConversationId, reply.Language));
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_calls.Usage);
            Assert.Empty(_repository.RulesRequests);
            Assert.Empty(_repository.PageRequests);
            Assert.Empty(_repository.ForeignRequests);
            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole], _repository.Stored.Select(stored => stored.Role));
            Assert.Equal(["How do I add a family?", "Open Families and choose Add."], _repository.Stored.Select(stored => stored.Content));
            Assert.All(_repository.Stored, stored => Assert.Equal((500L, 31), (stored.ConversationId, stored.UserId)));
            Assert.Equal("How do I add a family?", Assert.Single(_repository.Started).Title);
            var hit = Assert.Single(_faqChat.FaqAnswers);
            Assert.Equal((7, 5, 500L, 700L, "parish", "/families", "en"), (hit.FaqId, hit.AccountId, hit.ConversationId, hit.SavedTokens, hit.PortalCode, hit.RoutePath, hit.Language));
            Assert.Empty(_faqChat.ModelAnswers);
        }

        /// <summary>
        /// A FAQ hit inside an existing conversation of the user adds the two messages to it and starts no new one.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FaqHitInExistingConversation_StartsNoNewConversation()
        {
            _faqChat.Answer = FaqAnswer();
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };

            var reply = Reply(await Service().SendAIChatMessageAsync(Message(conversationId: 77)));

            Assert.Equal(77L, reply.ConversationId);
            Assert.Empty(_repository.Started);
            Assert.All(_repository.Stored, stored => Assert.Equal(77L, stored.ConversationId));
        }

        /// <summary>
        /// A FAQ hit is reported as the FIRST message when the conversation is new, or started with no message in it yet; a FAQ hit in a conversation that already has a message is NOT the first (the statistic of a
        /// steered history is not counted), and with the statistics off the history is not even read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FaqHit_ReportsWhetherItIsTheFirstMessage()
        {
            _faqChat.Answer = FaqAnswer();
            await Service().SendAIChatMessageAsync(Message());
            Assert.True(Assert.Single(_faqChat.FaqAnswers).IsFirstTurn);

            _faqChat.FaqAnswers.Clear();
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };
            _repository.Messages = [];
            await Service().SendAIChatMessageAsync(Message(conversationId: 77));
            Assert.True(Assert.Single(_faqChat.FaqAnswers).IsFirstTurn);

            _faqChat.FaqAnswers.Clear();
            _repository.Messages = [new AIChatMessageResult { Role = AIChatLimits.UserRole, Content = "An earlier question" }];
            await Service().SendAIChatMessageAsync(Message(conversationId: 77));
            Assert.False(Assert.Single(_faqChat.FaqAnswers).IsFirstTurn);
        }

        /// <summary>
        /// The model answer of a message with no earlier turn is reported as the first message; with an earlier turn in the history it is not; and a reply that the reply screen found another organization's name in
        /// is reported so the statistic does not scan the reply for names a second time.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ModelAnswer_ReportsTheFirstMessageAndTheForeignNames()
        {
            await Service().SendAIChatMessageAsync(Message());
            var first = Assert.Single(_faqChat.ModelAnswers);
            Assert.True(first.IsFirstTurn);
            Assert.False(first.ReplyHasForeignNames);

            _faqChat.ModelAnswers.Clear();
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };
            _repository.Messages = [new AIChatMessageResult { Role = AIChatLimits.UserRole, Content = "An earlier question" }, new AIChatMessageResult { Role = AIChatLimits.AssistantRole, Content = "An earlier answer" }];
            await Service().SendAIChatMessageAsync(Message(conversationId: 77));
            Assert.False(Assert.Single(_faqChat.ModelAnswers).IsFirstTurn);

            _faqChat.ModelAnswers.Clear();
            _repository.Messages = [];
            _repository.ForeignNames = ["St Mary Parish"];
            _modelCall.Response = ChatTestData.Answer("Ask St Mary Parish about /families.");
            await Service().SendAIChatMessageAsync(Message(conversationId: 77));
            var withName = Assert.Single(_faqChat.ModelAnswers);
            Assert.True(withName.ReplyHasForeignNames);
            Assert.True(withName.IsRefused);
        }

        /// <summary>
        /// The lookup is made with the portal of the token, the page of the request and the language the chat answers in (Spanish for a Spanish user), and the warning text of an organization that used most of its
        /// tokens is added to a FAQ answer like to a model answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FaqHit_UsesTheTokenPortalTheResolvedLanguageAndTheWarning()
        {
            _faqChat.Answer = FaqAnswer();
            _repository.Access!.UserLanguage = "es";
            _repository.Access.IsWarning = true;

            var reply = Reply(await Service().SendAIChatMessageAsync(Message("¿Cómo agrego una familia?")));

            var lookup = Assert.Single(_faqChat.Lookups);
            Assert.Equal(("parish", "/families", "es", "¿Cómo agrego una familia?"), (lookup.PortalCode, lookup.RoutePath, lookup.Language, lookup.Message));
            Assert.Equal(AIChatMessages.LimitWarningEs, reply.WarningText);
            Assert.Equal("es", reply.Language);
        }

        /// <summary>
        /// A message with no page route is looked up with no route (the entries of every page can still answer).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_NoRoute_LooksUpWithNoRoute()
        {
            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = string.Empty });

            Assert.Null(Assert.Single(_faqChat.Lookups).RoutePath);
        }

        // ---- the FAQ is behind the same gates ----

        /// <summary>
        /// A blocked account (token limit reached or no budget) is still blocked: the FAQ is not consulted and nothing is sent.
        /// </summary>
        /// <param name="reason">The access reason.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIAssistantReason.LimitReached)]
        public async Task SendAIChatMessageAsync_BlockedAccount_StaysBlockedAndSkipsTheFaq(AIAssistantReason reason)
        {
            _faqChat.Answer = FaqAnswer();
            _repository.Access!.ReasonCode = (int)reason;

            var reply = Reply(await Service().SendAIChatMessageAsync(Message()));

            Assert.True(reply.IsBlocked);
            Assert.False(reply.IsFromFaq);
            Assert.Empty(_faqChat.Lookups);
            Assert.Empty(_repository.Stored);
        }

        /// <summary>
        /// A user who may not use the assistant is refused with 403 before the FAQ; a message the rule engine stops is refused before the FAQ; a conversation that is not the user's is 404 before the FAQ.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_RefusedAccessStoppedMessageOrForeignConversation_SkipTheFaq()
        {
            _faqChat.Answer = FaqAnswer();
            _repository.Access!.ReasonCode = (int)AIAssistantReason.UserNotAllowed;
            var forbidden = await Service().SendAIChatMessageAsync(Message());
            _repository.Access.ReasonCode = (int)AIAssistantReason.Ok;
            var stopped = await Service().SendAIChatMessageAsync(Message("My password: hunter2hunter2!"));
            _repository.Conversation = null;
            var notFound = await Service().SendAIChatMessageAsync(Message(conversationId: 77));

            Assert.Equal(ErrorCodes.Forbidden, forbidden.StatusCode);
            Assert.True(Reply(stopped).IsRefused);
            Assert.Equal(ErrorCodes.NotFound, notFound.StatusCode);
            Assert.Empty(_faqChat.Lookups);
            Assert.Empty(_repository.Stored);
        }

        // ---- no FAQ answer: the model answers and the statistic is recorded ----

        /// <summary>
        /// With no FAQ answer the model answers as before (IsFromFaq false, usage recorded) and the question is reported as answered by the model with the answer that was shown.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_NoFaqAnswer_ModelAnswersAndTheStatisticIsReported()
        {
            var reply = Reply(await Service().SendAIChatMessageAsync(Message()));

            Assert.False(reply.IsFromFaq);
            Assert.Single(_modelCall.Requests);
            Assert.Single(_calls.Usage);
            var model = Assert.Single(_faqChat.ModelAnswers);
            Assert.Equal(("parish", "/families", "en", "How do I add a family?", "To add a family open /families and choose Add.", false), (model.PortalCode, model.RoutePath, model.Language, model.Message, model.Reply, model.IsRefused));
            Assert.Empty(_faqChat.FaqAnswers);
        }

        /// <summary>
        /// When a safety rule replaces the model answer the statistic says it was refused (the service keeps no sample of it); when the provider fails there is no answer and no statistic.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ReplacedAnswerIsFlagged_ProviderFailureRecordsNothing()
        {
            _modelCall.Response = ChatTestData.Answer("Open /not-a-page and choose Add.");
            await Service().SendAIChatMessageAsync(Message());
            Assert.True(Assert.Single(_faqChat.ModelAnswers).IsRefused);

            _faqChat.ModelAnswers.Clear();
            _modelCall.Response = ChatTestData.Failure(AIAdapterError.Unavailable);
            var failed = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(AIAssistantErrorCodes.ServiceUnavailable, failed.StatusCode);
            Assert.Empty(_faqChat.ModelAnswers);
        }

        // ---- the real FAQ side over fake repositories ----

        /// <summary>
        /// With the real FAQ side: an exact entry answers with no model call, the hit is recorded with the saved-token estimate of the entry (a usage row with Source FAQ and no tokens is what the procedure writes
        /// for it) and no model usage row is written.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_ExactEntry_SkipsTheModelAndRecordsTheSavedTokens()
        {
            _faq.Exact = new AIFaqAnswerResult { Id = 7, Language = "en", AnswerText = "Open Families and choose Add.", EstimatedTokensSaved = 700 };

            var reply = Reply(await Service(RealFaqChat()).SendAIChatMessageAsync(Message()));

            Assert.True(reply.IsFromFaq);
            Assert.Equal("Open Families and choose Add.", reply.Reply);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_calls.Usage);
            var hit = Assert.Single(_faq.Hits);
            Assert.Equal((7, 5, 31, 500L, 700L), (hit.FaqId, hit.AccountId, hit.UserId, hit.ConversationId, hit.SavedTokens));
            var stat = Assert.Single(_questions.Recorded);
            Assert.Equal(AIQuestionAnswerSource.Faq, stat.AnswerSource);
            Assert.Null(stat.SampleQuestion);
        }

        /// <summary>
        /// An entry of another language is never answered from: an English entry returned for a Spanish chat is refused and the model answers.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_EntryOfAnotherLanguage_IsRefusedAndTheModelAnswers()
        {
            _faq.Exact = new AIFaqAnswerResult { Id = 7, Language = "en", AnswerText = "Open Families and choose Add." };
            _repository.Access!.UserLanguage = "es";

            var reply = Reply(await Service(RealFaqChat()).SendAIChatMessageAsync(Message("¿Cómo agrego una familia?")));

            Assert.False(reply.IsFromFaq);
            Assert.Single(_modelCall.Requests);
            Assert.Empty(_faq.Hits);
        }

        /// <summary>
        /// A FAQ error (the lookup throws) never fails the chat: a warning is logged and the model answers as usual.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_LookupThrows_FallsThroughToTheModel()
        {
            _faq.Throws = true;

            var result = await Service(RealFaqChat()).SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.False(Reply(result).IsFromFaq);
            Assert.Single(_modelCall.Requests);
            Assert.Contains(_faqLogger.Entries, entry => entry.Contains("FAQ lookup failed", StringComparison.Ordinal));
        }

        /// <summary>
        /// A failing record of the hit, or of the statistic, never fails a FAQ answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_RecordingFails_TheFaqAnswerStillGoesOut()
        {
            _faq.Exact = new AIFaqAnswerResult { Id = 7, Language = "en", AnswerText = "Open Families and choose Add." };
            _faq.HitThrows = true;
            _questions.Throws = true;

            var result = await Service(RealFaqChat()).SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(Reply(result).IsFromFaq);
        }

        /// <summary>
        /// A question that looks like it carries personal data is never answered from the FAQ, even when an entry has exactly that text, and it is not counted in the statistics: the model answers and nothing about it
        /// is recorded.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_PersonalDataQuestion_IsNeverAnsweredFromTheFaqNorCounted()
        {
            _faq.Exact = new AIFaqAnswerResult { Id = 7, Language = "en", AnswerText = "Open Families and choose Add." };

            var reply = Reply(await Service(RealFaqChat()).SendAIChatMessageAsync(Message("Add the family of john@example.com")));

            Assert.False(reply.IsFromFaq);
            Assert.Single(_modelCall.Requests);
            Assert.Empty(_faq.Calls);
            Assert.Empty(_questions.Recorded);
        }

        /// <summary>
        /// A miss records the statistic of the model answer: the count with the sample question and the sample answer, and no user, account or organization in the record.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_Miss_RecordsTheStatisticWithTheSamples()
        {
            var reply = Reply(await Service(RealFaqChat()).SendAIChatMessageAsync(Message()));

            Assert.False(reply.IsFromFaq);
            var stat = Assert.Single(_questions.Recorded);
            Assert.Equal(("parish", "/families", "en", "How do I add a family?", "To add a family open /families and choose Add.", AIQuestionAnswerSource.Model), (stat.PortalCode, stat.RoutePath, stat.Language, stat.SampleQuestion, stat.SampleAnswer, stat.AnswerSource));
            Assert.Equal(AIFaqMatcher.Key("How do I add a family?"), stat.QuestionKeyHex);
        }

        /// <summary>
        /// With the FAQ switched off every question goes to the model; with the statistics off nothing is counted.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_SwitchedOff_GoesToTheModelAndCountsNothing()
        {
            _faq.Exact = new AIFaqAnswerResult { Id = 7, Language = "en", AnswerText = "Open Families and choose Add." };
            var setting = new AIChatSetting { FaqEnabled = false, QuestionStatEnabled = false };

            var reply = Reply(await Service(RealFaqChat(setting), setting).SendAIChatMessageAsync(Message()));

            Assert.False(reply.IsFromFaq);
            Assert.Empty(_faq.Calls);
            Assert.Empty(_questions.Recorded);
        }

        /// <summary>
        /// A blocked account is still blocked with the real FAQ side (an entry exists for the question, and it is not used).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RealFaq_BlockedAccount_IsStillBlocked()
        {
            _faq.Exact = new AIFaqAnswerResult { Id = 7, Language = "en", AnswerText = "Open Families and choose Add." };
            _repository.Access!.ReasonCode = (int)AIAssistantReason.LimitReached;

            var reply = Reply(await Service(RealFaqChat()).SendAIChatMessageAsync(Message()));

            Assert.True(reply.IsBlocked);
            Assert.False(reply.IsFromFaq);
            Assert.Empty(_faq.Calls);
        }
    }
}
