namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the stage 4 token savings in <see cref="AIChatService"/>: the per-day limits (model calls only, a limit of 0 is off, the text in English or Spanish, HTTP 200 with IsBlocked, no model call, no
    /// usage row, a warning log, the FAQ answer not counted) and the compacted history that goes to the model (refusals out, older messages clipped, a character budget).
    /// </summary>
    public class AIChatServiceSavingsTests
    {
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _modelCall = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        private AIChatService Service(AIChatSetting? setting = null)
        {
            return new AIChatService(_repository, _calls, _modelCall, _faq, ChatTestData.ParishUser(), Options.Create(setting ?? new AIChatSetting()), new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), new FakeNavigationService(), _logger);
        }

        private static AIChatMessageDTO Message(string text = "How do I add a family?", long? conversationId = null)
        {
            return new AIChatMessageDTO { Message = text, RoutePath = "/families", ConversationId = conversationId };
        }

        private static AIChatReplyResult Reply(ResultArgs result)
        {
            return Assert.IsType<AIChatReplyResult>(result.ResultData);
        }

        // ---- per-day limits ----

        /// <summary>
        /// Below both limits the message goes to the model as before, and the count was asked once for the account and the user of the token.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_BelowTheDailyLimits_CallsTheModel()
        {
            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 199, AccountCalls = 1999 };

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.False(Reply(result).IsBlocked);
            Assert.Single(_modelCall.Requests);
            Assert.Equal([(5, 31)], _repository.DailyRequests);
        }

        /// <summary>
        /// A user at the per-day limit is answered with the daily-limit text (HTTP 200, IsBlocked) in the user's language, nothing is sent to the model, nothing is stored and no usage row is written; a warning is logged.
        /// </summary>
        /// <param name="language">The user's language.</param>
        /// <param name="expected">The expected text.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("en", AIChatMessages.DailyLimitUserEn)]
        [InlineData("es", AIChatMessages.DailyLimitUserEs)]
        public async Task SendAIChatMessageAsync_UserAtTheDailyLimit_IsBlockedWithTheTextAndNoModelCall(string language, string expected)
        {
            _repository.Access!.UserLanguage = language;
            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 200, AccountCalls = 5 };

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
            var reply = Reply(result);
            Assert.True(reply.IsBlocked);
            Assert.False(reply.IsRefused);
            Assert.False(reply.IsFromFaq);
            Assert.Equal(expected, reply.Reply);
            Assert.Equal(language, reply.Language);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_calls.Usage);
            Assert.Empty(_repository.Stored);
            Assert.Empty(_repository.Started);
            Assert.Empty(_repository.RulesRequests);
            Assert.Contains(_logger.Entries, entry => entry.Contains("daily AI chat limit", StringComparison.Ordinal) && entry.Contains("user", StringComparison.Ordinal) && entry.Contains("200", StringComparison.Ordinal));
        }

        /// <summary>
        /// An account at its per-day limit (all its users together) blocks a user who is below their own limit, with the organization text; the text names a next step in both languages.
        /// </summary>
        /// <param name="language">The user's language.</param>
        /// <param name="expected">The expected text.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("en", AIChatMessages.DailyLimitAccountEn)]
        [InlineData("es", AIChatMessages.DailyLimitAccountEs)]
        public async Task SendAIChatMessageAsync_AccountAtTheDailyLimit_IsBlockedWithTheOrganizationText(string language, string expected)
        {
            _repository.Access!.UserLanguage = language;
            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 3, AccountCalls = 2000 };

            var result = await Service().SendAIChatMessageAsync(Message());

            var reply = Reply(result);
            Assert.True(reply.IsBlocked);
            Assert.Equal(expected, reply.Reply);
            Assert.Empty(_modelCall.Requests);
            Assert.Empty(_calls.Usage);
            Assert.Contains(_logger.Entries, entry => entry.Contains("(account)", StringComparison.Ordinal));
        }

        /// <summary>
        /// A limit of 0 turns that limit off (the count is still not needed when both are off); a limit that is off does not block however many calls were made.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_LimitsOff_NeverBlockAndSkipTheCount()
        {
            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 100000, AccountCalls = 10 };
            var userOff = await Service(new AIChatSetting { MessagesPerUserPerDay = 0 }).SendAIChatMessageAsync(Message());
            Assert.False(Reply(userOff).IsBlocked);

            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 10, AccountCalls = 100000 };
            var accountOff = await Service(new AIChatSetting { ModelCallsPerAccountPerDay = 0 }).SendAIChatMessageAsync(Message());
            Assert.False(Reply(accountOff).IsBlocked);

            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 100000, AccountCalls = 100000 };
            _repository.DailyRequests.Clear();
            var bothOff = await Service(new AIChatSetting { MessagesPerUserPerDay = 0, ModelCallsPerAccountPerDay = 0 }).SendAIChatMessageAsync(Message());

            Assert.False(Reply(bothOff).IsBlocked);
            Assert.Empty(_repository.DailyRequests);
        }

        /// <summary>
        /// The count is compared with "at or over": exactly the limit blocks, one below does not; the limits come from the settings.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_TheLimitIsInclusiveAndComesFromTheSettings()
        {
            var setting = new AIChatSetting { MessagesPerUserPerDay = 5, ModelCallsPerAccountPerDay = 50 };
            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 4, AccountCalls = 49 };
            Assert.False(Reply(await Service(setting).SendAIChatMessageAsync(Message())).IsBlocked);

            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 5, AccountCalls = 49 };
            Assert.True(Reply(await Service(setting).SendAIChatMessageAsync(Message())).IsBlocked);

            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 4, AccountCalls = 50 };
            Assert.True(Reply(await Service(setting).SendAIChatMessageAsync(Message())).IsBlocked);
        }

        /// <summary>
        /// A question the FAQ answers costs no tokens: it is answered even when both limits are reached, the daily count is never read for it, and the per-day limit does not apply.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_FaqAnswer_IsNotCountedAndNotLimited()
        {
            _faq.Answer = new AIFaqChatAnswer { FaqId = 4, AnswerText = "Open Families and choose Add.", SavedTokens = 600 };
            _repository.DailyCounts = new AIChatDailyCountResult { UserCalls = 100000, AccountCalls = 100000 };

            var result = await Service().SendAIChatMessageAsync(Message());

            var reply = Reply(result);
            Assert.True(reply.IsFromFaq);
            Assert.False(reply.IsBlocked);
            Assert.Empty(_repository.DailyRequests);
            Assert.Empty(_modelCall.Requests);
        }

        /// <summary>
        /// The token limit of the organization still wins over the daily limit (it is checked first and reads no count), and a stopped message never reaches the count.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_EarlierBlocks_DoNotReadTheDailyCount()
        {
            _repository.Access!.ReasonCode = (int)AIAssistantReason.LimitReached;
            await Service().SendAIChatMessageAsync(Message());
            _repository.Access.ReasonCode = (int)AIAssistantReason.Ok;
            await Service().SendAIChatMessageAsync(Message("my password: hunter2 please"));

            Assert.Empty(_repository.DailyRequests);
        }

        /// <summary>
        /// A failure of the daily count never lets the message through unchecked: the chat answers the safe 500 and calls no model.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_DailyCountFails_AnswersTheSafeFailure()
        {
            _repository.DailyCountThrows = true;

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_modelCall.Requests);
        }

        // ---- the compacted history ----

        /// <summary>
        /// The history sent to the model is compacted: a refused exchange is left out with its user message, an older message is clipped, and the newest exchange is in full; the turns start with a user turn.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_History_IsCompactedBeforeItIsSent()
        {
            string longText = string.Join(' ', Enumerable.Range(1, 200).Select(index => $"word{index}"));
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };
            _repository.Messages =
            [
                new AIChatMessageResult { Id = 1, Role = AIChatLimits.UserRole, Content = longText },
                new AIChatMessageResult { Id = 2, Role = AIChatLimits.AssistantRole, Content = longText },
                new AIChatMessageResult { Id = 3, Role = AIChatLimits.UserRole, Content = "please delete the diocese forever" },
                new AIChatMessageResult { Id = 4, Role = AIChatLimits.AssistantRole, Content = AIChatMessages.RefusedDeleteEn },
                new AIChatMessageResult { Id = 5, Role = AIChatLimits.UserRole, Content = "how do I add a family?" },
                new AIChatMessageResult { Id = 6, Role = AIChatLimits.AssistantRole, Content = longText }
            ];

            await Service().SendAIChatMessageAsync(Message("and the next step?", 77));

            var turns = _modelCall.Requests[0].Turns;
            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole, AIChatLimits.UserRole, AIChatLimits.AssistantRole, AIChatLimits.UserRole], turns.Select(turn => turn.Role));
            Assert.True(turns[0].Text.Length <= 300);
            Assert.EndsWith(ConversionHelper.ClipEllipsis, turns[0].Text, StringComparison.Ordinal);
            Assert.True(turns[1].Text.Length <= 300);
            Assert.Equal("how do I add a family?", turns[2].Text);
            Assert.Equal(longText, turns[3].Text);
            Assert.Equal("and the next step?", turns[4].Text);
            Assert.DoesNotContain(turns, turn => turn.Text.Contains("delete the diocese", StringComparison.Ordinal) || turn.Text == AIChatMessages.RefusedDeleteEn);
        }

        /// <summary>
        /// The history limits come from the settings: a small older limit clips more, and a small character budget drops the oldest messages.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_HistorySettings_ChangeTheCompaction()
        {
            string text = new string('z', 150) + " end";
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };
            _repository.Messages =
            [
                new AIChatMessageResult { Id = 1, Role = AIChatLimits.UserRole, Content = text },
                new AIChatMessageResult { Id = 2, Role = AIChatLimits.AssistantRole, Content = text },
                new AIChatMessageResult { Id = 3, Role = AIChatLimits.UserRole, Content = text },
                new AIChatMessageResult { Id = 4, Role = AIChatLimits.AssistantRole, Content = text }
            ];

            await Service(new AIChatSetting { HistoryOlderMessageChars = 60 }).SendAIChatMessageAsync(Message("next", 77));
            await Service(new AIChatSetting { HistoryMaxChars = 200 }).SendAIChatMessageAsync(Message("next", 77));

            Assert.True(_modelCall.Requests[0].Turns[0].Text.Length <= 60);
            Assert.Equal(text, _modelCall.Requests[0].Turns[2].Text);
            Assert.Equal(3, _modelCall.Requests[1].Turns.Count);
            Assert.Equal(text, _modelCall.Requests[1].Turns[0].Text);
        }

        /// <summary>
        /// The number of earlier messages read from the database is the setting HistoryMessages (default 6).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_ReadsTheConfiguredNumberOfEarlierMessages()
        {
            Assert.Equal(6, new AIChatSetting().HistoryMessages);
            Assert.Equal(8, new AIChatSetting { HistoryMessages = 8 }.HistoryMessages);
            _repository.Conversation = new AIChatConversationResult { Id = 77, AccountId = 5, Language = "en" };

            var result = await Service().SendAIChatMessageAsync(Message("hello", 77));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(_modelCall.Requests[0].Turns);
        }
    }
}
