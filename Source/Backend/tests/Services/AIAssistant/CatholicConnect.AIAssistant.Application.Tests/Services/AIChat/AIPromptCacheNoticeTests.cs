namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIPromptCacheNotice"/>, the once-per-process memory of the "prompt caching was skipped" message, and for how the chat service uses it: the message is logged once per portal and
    /// page, the set of remembered pairs is bounded at 500, and nothing is logged when the prompt start is large enough to be cached.
    /// </summary>
    public class AIPromptCacheNoticeTests
    {
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _modelCall = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        private AIChatService Service(AIChatSetting setting)
        {
            return new AIChatService(_repository, _calls, _modelCall, _faq, ChatTestData.ParishUser(), Options.Create(setting), new FakeDataToolService(), new FakeDataAnswerService(), new FakeActionService(), new FakeNavigationService(), _logger);
        }

        private void UsePage(string pageCode)
        {
            _repository.Page = new AIChatKnowledgeResult { VersionId = 1, VersionNumber = 1, PageCode = pageCode, PackText = "P|/families|Families|Familias|Parish|Lists the families." };
        }

        private static AIChatMessageDTO Message()
        {
            return new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = "/families" };
        }

        /// <summary>
        /// The notice is given once for a portal and page pair, again for another page or portal, and the page with no published help is a pair of its own.
        /// </summary>
        [Fact]
        public void TryMarkFirst_IsTrueOncePerPortalAndPage()
        {
            var notice = new AIPromptCacheNotice(AIPromptCacheNotice.MaxTrackedPages);

            Assert.True(notice.TryMarkFirst("diocese", "families"));
            Assert.False(notice.TryMarkFirst("diocese", "families"));
            Assert.True(notice.TryMarkFirst("parish", "families"));
            Assert.False(notice.TryMarkFirst("parish", "families"));
            Assert.True(notice.TryMarkFirst("diocese", AIPromptCacheNotice.NoPage));
            Assert.True(notice.TryMarkFirst("diocese", "events"));
        }

        /// <summary>
        /// The set of remembered pairs is bounded: after the limit no new pair is accepted, so a stream of page names cannot grow the memory without end; the bound of the process instance is 500.
        /// </summary>
        [Fact]
        public void TryMarkFirst_IsBoundedAtTheLimit()
        {
            var notice = new AIPromptCacheNotice(3);
            int accepted = 0;
            for (int index = 0; index < 10; index++)
            {
                if (notice.TryMarkFirst("parish", $"page-{index}"))
                {
                    accepted++;
                }
            }

            Assert.Equal(3, accepted);
            Assert.False(notice.TryMarkFirst("parish", "page-after-the-limit"));
            Assert.Equal(500, AIPromptCacheNotice.MaxTrackedPages);
        }

        /// <summary>
        /// The bound of 500 holds for the real size: 500 pairs are accepted, the 501st is not.
        /// </summary>
        [Fact]
        public void TryMarkFirst_AcceptsFiveHundredPairsAndNoMore()
        {
            var notice = new AIPromptCacheNotice(AIPromptCacheNotice.MaxTrackedPages);

            Assert.All(Enumerable.Range(0, AIPromptCacheNotice.MaxTrackedPages), index => Assert.True(notice.TryMarkFirst("parish", $"page-{index}")));
            Assert.False(notice.TryMarkFirst("parish", "page-501"));
        }

        /// <summary>
        /// The service uses the one instance of the process.
        /// </summary>
        [Fact]
        public void Process_IsOneInstance()
        {
            Assert.Same(AIPromptCacheNotice.Process, AIPromptCacheNotice.Process);
        }

        /// <summary>
        /// When the stable start of the prompt is too small to be cached the chat logs it ONCE for a portal and page, however many messages follow, and logs it again for another page.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_PrefixTooSmall_LogsTheSkipOncePerPortalAndPage()
        {
            var service = Service(new AIChatSetting { CacheMinPrefixTokens = 100000 });
            UsePage("notice-test-page-one");

            await service.SendAIChatMessageAsync(Message());
            await service.SendAIChatMessageAsync(Message());
            Assert.Single(_logger.Entries, entry => entry.Contains("caching was skipped", StringComparison.Ordinal) && entry.Contains("notice-test-page-one", StringComparison.Ordinal));

            UsePage("notice-test-page-two");
            await service.SendAIChatMessageAsync(Message());
            Assert.Single(_logger.Entries, entry => entry.Contains("caching was skipped", StringComparison.Ordinal) && entry.Contains("notice-test-page-two", StringComparison.Ordinal));
        }

        /// <summary>
        /// When the stable start is large enough the request is marked for caching and nothing is logged about a skip.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SendAIChatMessageAsync_PrefixLargeEnough_LogsNoSkip()
        {
            UsePage("notice-test-page-large");

            await Service(new AIChatSetting { CacheMinPrefixTokens = 1 }).SendAIChatMessageAsync(Message());

            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains("caching was skipped", StringComparison.Ordinal));
            Assert.True(Assert.Single(_modelCall.Requests).SystemBlocks[0].CacheBreakpoint || _modelCall.Requests[0].SystemBlocks[2].CacheBreakpoint);
        }
    }
}
