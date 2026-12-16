namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the way the thumbs teach the FAQ in <see cref="AIChatService"/>: the answer is stored with the link the feedback needs (the FAQ entry it came from, the page route and whether the question was
    /// counted), a saved rating tells the FAQ side the rating before and after, a rating that was not saved tells it nothing, and a failure of the learning step never loses the rating. The last group wires the
    /// real FAQ side to fake repositories.
    /// </summary>
    public class AIChatServiceFeedbackLearningTests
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
            return new AIChatService(_repository, _calls, _modelCall, faqChat ?? _faqChat, ChatTestData.ParishUser(), Options.Create(setting ?? new AIChatSetting()), new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), new FakeNavigationService(), _logger);
        }

        private AIFaqChatService RealFaqChat(AIChatSetting? setting = null)
        {
            var options = Options.Create(setting ?? new AIChatSetting());
            return new AIFaqChatService(_faq, _questions, _repository, new AIFaqScreeningService(_repository, _names, options), _names, ChatTestData.ParishUser(), options, _faqLogger);
        }

        private static AIChatRatedQuestionResult Rated(string question = "How do I add a family?", int? faqEntryId = null, bool tracked = true, bool firstTurn = true)
        {
            return new AIChatRatedQuestionResult { MessageId = 55, Language = "en", QuestionText = question, RoutePath = "/families", FaqEntryId = faqEntryId, QuestionTracked = tracked, IsFirstTurn = firstTurn };
        }

        private static AIFaqFeedbackRequest Request(int previous, int rating)
        {
            return new AIFaqFeedbackRequest { PortalCode = AIChatLimits.ParishPortal, MessageId = 55, AccountId = 5, PreviousRating = previous, Rating = rating };
        }

        // ---- the link stored with an answer ----

        /// <summary>
        /// An answer from the FAQ is stored with the entry it came from, the page route and the counted flag; the question of the user carries none of these.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FaqAnswer_StoresTheEntryTheRouteAndTheCountedFlag()
        {
            _faqChat.Answer = new AIFaqChatAnswer { FaqId = 7, AnswerText = "Open Families and choose Add.", SavedTokens = 700 };

            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = "/families" });

            var question = _repository.Stored.Single(stored => stored.Role == AIChatLimits.UserRole);
            var answer = _repository.Stored.Single(stored => stored.Role == AIChatLimits.AssistantRole);
            Assert.Equal((7, "/families", true), (answer.FaqEntryId, answer.RoutePath, answer.QuestionTracked));
            Assert.Equal((null, null, false), (question.FaqEntryId, question.RoutePath, question.QuestionTracked));
        }

        /// <summary>
        /// A plain model answer to the first message is stored with the page route and the counted flag and no FAQ entry; with the statistics switched off nothing is counted.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ModelAnswerToTheFirstMessage_IsStoredAsCounted()
        {
            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = "/families" });
            var answer = _repository.Stored.Single(stored => stored.Role == AIChatLimits.AssistantRole);

            Assert.Equal((null, "/families", true), (answer.FaqEntryId, answer.RoutePath, answer.QuestionTracked));

            _repository.Stored.Clear();
            await Service(setting: new AIChatSetting { QuestionStatEnabled = false }).SendAIChatMessageAsync(new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = "/families" });
            Assert.False(_repository.Stored.Single(stored => stored.Role == AIChatLimits.AssistantRole).QuestionTracked);
        }

        /// <summary>
        /// A reply to a later message of a conversation is not counted (only the first message of a conversation is a question of the statistics).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_LaterMessage_IsNotCounted()
        {
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };
            _repository.Messages = [new AIChatMessageResult { Role = AIChatLimits.UserRole, Content = "An earlier question" }, new AIChatMessageResult { Role = AIChatLimits.AssistantRole, Content = "An earlier answer" }];

            await Service().SendAIChatMessageAsync(new AIChatMessageDTO { Message = "And the second one?", RoutePath = "/families", ConversationId = 77 });

            Assert.False(_repository.Stored.Single(stored => stored.Role == AIChatLimits.AssistantRole).QuestionTracked);
        }

        // ---- the rating tells the FAQ side ----

        /// <summary>
        /// A saved rating tells the FAQ side the rating before and after, the portal, the account and the answer; the rating itself is saved first and the status is 200.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIChatFeedbackAsync_Saved_ReportsThePreviousAndTheNewRating()
        {
            _repository.PreviousRating = 1;

            var result = await Service().SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 55, Rating = 2 });

            Assert.Equal((ErrorCodes.Success, AIChatMessages.FeedbackSaved), (result.StatusCode, result.StatusMessage));
            var report = Assert.Single(_faqChat.Feedbacks);
            Assert.Equal(("parish", 55L, _repository.Access!.AccountId, 1, 2), (report.PortalCode, report.MessageId, report.AccountId, report.PreviousRating, report.Rating));
            Assert.Single(_repository.Feedback);
        }

        /// <summary>
        /// A rating that reached no row (not the user's answer) and a refused account tell the FAQ side nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIChatFeedbackAsync_NotSaved_ReportsNothing()
        {
            _repository.ChangeAffected = 0;
            var missing = await Service().SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 56, Rating = 1 });
            var anonymous = await new AIChatService(_repository, _calls, _modelCall, _faqChat, new UserContextData(), Options.Create(new AIChatSetting()), new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), new FakeNavigationService(), _logger)
                .SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 56, Rating = 1 });

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Empty(_faqChat.Feedbacks);
        }

        // ---- the real FAQ side ----

        /// <summary>
        /// A thumbs up on the first answer of a conversation adds to the statistic of the question: the key is the key of the question text, the portal, language and page route come from the stored answer, the
        /// rating before is 0 and after is 1.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_FirstTurnQuestion_RecordsTheKeyAndTheRatings()
        {
            _repository.RatedQuestion = Rated();

            await RealFaqChat().RecordFeedbackAsync(Request(0, 1));

            Assert.Equal((55L, 31, 5), (_repository.RatedQuestionReads.Single().MessageId, _repository.RatedQuestionReads.Single().UserId, _repository.RatedQuestionReads.Single().AccountId));
            var feedback = Assert.Single(_questions.Feedbacks);
            Assert.Equal(("parish", "/families", "en", AIFaqMatcher.Key("How do I add a family?"), null, 0, 1), (feedback.PortalCode, feedback.RoutePath, feedback.Language, feedback.QuestionKeyHex, feedback.FeedbackFaqId, feedback.PreviousRating, feedback.Rating));
        }

        /// <summary>
        /// The key of the statistic is the same key the chat used when it counted the question, so the thumb reaches the same row.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_KeyIsTheKeyTheChatCounted()
        {
            _repository.RatedQuestion = Rated("  HOW do I add a family??  ");
            await RealFaqChat().RecordFeedbackAsync(Request(0, 1));

            await RealFaqChat().FindAnswerAsync(new AIFaqChatRequest { PortalCode = "parish", RoutePath = "/families", Language = "en", Message = "how do i add a family" });

            Assert.Equal(AIFaqMatcher.Key("how do i add a family"), Assert.Single(_questions.Feedbacks).QuestionKeyHex);
        }

        /// <summary>
        /// A changed rating and a removed rating are reported with their previous and new values; an unchanged rating is a no-op that reads nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_ChangedRemovedAndUnchangedRatings()
        {
            _repository.RatedQuestion = Rated();

            await RealFaqChat().RecordFeedbackAsync(Request(1, 2));
            await RealFaqChat().RecordFeedbackAsync(Request(2, 0));
            await RealFaqChat().RecordFeedbackAsync(Request(2, 2));

            Assert.Equal([(1, 2), (2, 0)], _questions.Feedbacks.Select(feedback => (feedback.PreviousRating, feedback.Rating)));
            Assert.Equal(2, _repository.RatedQuestionReads.Count);
        }

        /// <summary>
        /// An answer with no user message before it (nothing to resolve) records nothing and does not fail.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_NoPrecedingMessage_RecordsNothing()
        {
            _repository.RatedQuestion = null;

            await RealFaqChat().RecordFeedbackAsync(Request(0, 1));

            Assert.Empty(_questions.Feedbacks);
            Assert.Single(_faqLogger.Entries);
        }

        /// <summary>
        /// A question that was not counted (later turn, not tracked, statistics off, personal data, an organization name or a person name) has no statistic to move: nothing is recorded when no FAQ entry answered.
        /// </summary>
        /// <param name="question">The question text.</param>
        /// <param name="tracked">Whether the chat counted the question.</param>
        /// <param name="firstTurn">Whether it was the first turn.</param>
        /// <param name="statistics">Whether the statistics are on.</param>
        /// <param name="organization">Whether the text holds an organization name.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("How do I add a family?", false, true, true, false)]
        [InlineData("How do I add a family?", true, false, true, false)]
        [InlineData("How do I add a family?", true, true, false, false)]
        [InlineData("Add john@example.com to my family", true, true, true, false)]
        [InlineData("Call 555-123-4567 about the family", true, true, true, false)]
        [InlineData("???", true, true, true, false)]
        [InlineData("How do I add the St Mary family?", true, true, true, true)]
        public async Task RecordFeedbackAsync_QuestionNotCounted_RecordsNothing(string question, bool tracked, bool firstTurn, bool statistics, bool organization)
        {
            _repository.RatedQuestion = Rated(question, tracked: tracked, firstTurn: firstTurn);
            _names.Contains = organization;

            await RealFaqChat(new AIChatSetting { QuestionStatEnabled = statistics }).RecordFeedbackAsync(Request(0, 1));

            Assert.Empty(_questions.Feedbacks);
        }

        /// <summary>
        /// An answer that came from a FAQ entry moves the counters of the entry (and flags it on a thumbs down) even when the question itself is not counted; no statistic key is sent then.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_FaqAnswer_ReportsTheEntryEvenWhenTheQuestionIsNotCounted()
        {
            _repository.RatedQuestion = Rated("Add john@example.com to my family", faqEntryId: 7, tracked: false);

            await RealFaqChat().RecordFeedbackAsync(Request(0, 2));

            var feedback = Assert.Single(_questions.Feedbacks);
            Assert.Equal((7, null, 0, 2), (feedback.FeedbackFaqId, feedback.QuestionKeyHex, feedback.PreviousRating, feedback.Rating));
        }

        /// <summary>
        /// An answer of the FAQ to a counted question reports both the key and the entry.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_CountedFaqAnswer_ReportsTheKeyAndTheEntry()
        {
            _repository.RatedQuestion = Rated(faqEntryId: 7);

            await RealFaqChat().RecordFeedbackAsync(Request(0, 1));

            var feedback = Assert.Single(_questions.Feedbacks);
            Assert.Equal((7, AIFaqMatcher.Key("How do I add a family?")), (feedback.FeedbackFaqId, feedback.QuestionKeyHex));
        }

        /// <summary>
        /// When the list of organization names cannot be read, the question is treated as not countable (fail closed) and nothing is sent.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_NameCheckFails_SendsNoKey()
        {
            _repository.RatedQuestion = Rated();
            _names.Throws = true;

            await RealFaqChat().RecordFeedbackAsync(Request(0, 1));

            Assert.Empty(_questions.Feedbacks);
        }

        /// <summary>
        /// A failure of the counter update is logged and never thrown, so the rating the user gave is not lost: through the chat service the status stays 200 and the rating row was saved first.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIChatFeedbackAsync_CounterUpdateFails_StillSavesTheRating()
        {
            _repository.RatedQuestion = Rated();
            _questions.Throws = true;

            var result = await Service(RealFaqChat()).SaveAIChatFeedbackAsync(new AIChatFeedbackDTO { MessageId = 55, Rating = 1 });

            Assert.Equal((ErrorCodes.Success, AIChatMessages.FeedbackSaved), (result.StatusCode, result.StatusMessage));
            Assert.Single(_repository.Feedback);
            Assert.NotEmpty(_faqLogger.Entries);
        }

        /// <summary>
        /// A failure of the read of the question behind the answer is logged and never thrown either.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_ReadFails_IsLoggedAndNotThrown()
        {
            _repository.RatedQuestion = Rated();
            _repository.Throws = true;

            await RealFaqChat().RecordFeedbackAsync(Request(0, 1));

            Assert.Empty(_questions.Feedbacks);
            Assert.Single(_faqLogger.Entries);
        }

        /// <summary>
        /// A missing request is a programming error, not a service answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RecordFeedbackAsync_NullRequest_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => RealFaqChat().RecordFeedbackAsync(null!));
        }
    }
}
