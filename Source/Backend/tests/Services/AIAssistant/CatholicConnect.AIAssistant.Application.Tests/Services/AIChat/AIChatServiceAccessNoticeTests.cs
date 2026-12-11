namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the access notice inside <see cref="AIChatService"/>: a request to add or change something on a page the role may not write is answered with the fixed notice (flagged <c>IsAccessDenied</c>), stored in the
    /// conversation, with no model call, no FAQ lookup and no usage row; with no notice the chat is exactly as before.
    /// </summary>
    public class AIChatServiceAccessNoticeTests
    {
        private const string Notice = "You do not have permission to add or change records on \"Announcements\".";

        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly FakeAIModelCallService _model = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly FakeDataToolService _tools = new();
        private readonly FakeActionService _actions = new();
        private readonly CapturingLogger<AIChatService> _logger = new();

        /// <summary>Starts every test with the access answer of a Diocese portal account (no parish).</summary>
        public AIChatServiceAccessNoticeTests()
        {
            _repository.Access!.AccountParishId = null;
        }

        private AIChatService Service()
        {
            return new AIChatService(_repository, _calls, _model, _faq, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting()), _tools, new FakeDataAnswerService(), _actions, new FakeNavigationService(), _logger);
        }

        private static AIChatMessageDTO Message(string text = "Create an announcement about Christmas")
        {
            return new AIChatMessageDTO { Message = text, RoutePath = "/announcements" };
        }

        /// <summary>With a notice the reply is the notice, flagged, stored with the user's message in a new conversation, and nothing else runs: no FAQ, no model, no usage row.</summary>
        [Fact]
        public async Task Send_NoticeGiven_AnswersTheNoticeAndCallsNothingElse()
        {
            _actions.AccessNotice = Notice;

            var result = await Service().SendAIChatMessageAsync(Message());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.Equal((Notice, true, false, false), (reply.Reply, reply.IsAccessDenied, reply.IsRefused, reply.IsFromFaq));
            Assert.Equal(_repository.StartedId, reply.ConversationId);
            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole], _repository.Stored.Select(item => item.Role));
            Assert.Equal(Notice, _repository.Stored[1].Content);
            Assert.Empty(_model.Requests);
            Assert.Empty(_faq.Lookups);
            Assert.Empty(_calls.Usage);
        }

        /// <summary>The notice is asked for the portal of the token, the trimmed message and the chat language.</summary>
        [Fact]
        public async Task Send_AsksForTheNoticeWithTheMessage()
        {
            await Service().SendAIChatMessageAsync(Message("  Add a vicariate  "));

            Assert.Equal(["Add a vicariate"], _actions.NoticeRequests);
        }

        /// <summary>With no notice the chat is exactly as before: the FAQ is asked and the model answers, and the reply is not flagged.</summary>
        [Fact]
        public async Task Send_NoNotice_IsTheOrdinaryChat()
        {
            _actions.AccessNotice = null;

            var result = await Service().SendAIChatMessageAsync(Message());

            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.False(reply.IsAccessDenied);
            Assert.Single(_faq.Lookups);
            Assert.Single(_model.Requests);
        }

        /// <summary>A form the portal opens for a short request is the whole answer: the form travels with the standard text, the two messages are stored, and nothing else runs (no FAQ, no model, no usage row).</summary>
        [Fact]
        public async Task Send_FormOpened_AnswersTheFormAndCallsNothingElse()
        {
            _actions.OpenForm = new AIActionFormResult { Code = "CreateAnnouncement", Title = "New Announcement", PageTitle = "Announcements" };

            var result = await Service().SendAIChatMessageAsync(Message("add a new announcement"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var reply = Assert.IsType<AIChatReplyResult>(result.ResultData);
            Assert.Equal("CreateAnnouncement", reply.Form?.Code);
            Assert.Contains("New Announcement", reply.Reply, StringComparison.Ordinal);
            Assert.False(reply.IsAccessDenied);
            Assert.Equal(_repository.StartedId, reply.ConversationId);
            Assert.Equal([AIChatLimits.UserRole, AIChatLimits.AssistantRole], _repository.Stored.Select(item => item.Role));
            Assert.Empty(_model.Requests);
            Assert.Empty(_faq.Lookups);
            Assert.Empty(_calls.Usage);
        }

        /// <summary>An access notice is given before a form is looked for: with a notice the form is not asked for.</summary>
        [Fact]
        public async Task Send_NoticeGiven_AsksForNoForm()
        {
            _actions.AccessNotice = Notice;

            await Service().SendAIChatMessageAsync(Message("add a new announcement"));

            Assert.Empty(_actions.FormRequests);
        }
    }
}
