namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the focused cards and the follow-ups in the reply of <see cref="AIChatService"/>: a data question that names one figure gets a card with only that figure, an overview question the full card; the reply
    /// carries up to three follow-up questions for tools the role may read, stored with the answer, and none for a refused answer.
    /// </summary>
    public class AIChatServiceFollowUpTests
    {
        private const string OverviewRequest = "{\"tool\":\"GetDioceseOverview\"}";

        private readonly FakeNavigationService _navigation = new();
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly ScriptedModelCallService _scripted = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly FakeDataToolService _tools = new();

        /// <summary>Starts every test with a Diocese portal account and the overview, events and announcements tools on offer.</summary>
        public AIChatServiceFollowUpTests()
        {
            _repository.Access!.AccountParishId = null;
            _tools.Offered = [.. AIDataToolCatalog.ForPortal(AIChatLimits.DiocesePortal).Where(tool => tool.Code is "GetDioceseOverview" or "GetUpcomingEvents" or "GetRecentAnnouncements")];
            _tools.Run = new AIDataToolRunResult
            {
                Status = AIDataToolRunStatus.Success,
                Result = new AIDataToolResult
                {
                    Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 3 },
                    Rows = [new AIDataToolRowResult { Label = "Parishes", Number = 40 }, new AIDataToolRowResult { Label = "Pastors", Number = 55 }, new AIDataToolRowResult { Label = "Staff", Number = 20 }]
                }
            };
        }

        private AIChatService Service()
        {
            var user = ChatTestData.DioceseUser();
            var options = Options.Create(new AIChatSetting());
            var answers = new AIDataAnswerService(_tools, _scripted, user, options, new FakeActionResolver(), TimeProvider.System, new CapturingLogger<AIDataAnswerService>());
            return new AIChatService(_repository, _calls, _scripted, _faq, user, options, _tools, answers, new FakeActionService(), _navigation, new CapturingLogger<AIChatService>());
        }

        private void Script(params string[] texts)
        {
            foreach (string text in texts)
            {
                _scripted.Answers.Enqueue(new AIAdapterResponse { Succeeded = true, Text = text, InputTokens = 5, OutputTokens = 5 });
            }
        }

        private static AIChatMessageDTO Message(string text)
        {
            return new AIChatMessageDTO { Message = text, RoutePath = "/dashboard" };
        }

        /// <summary>A question that names one figure gets a card with only that figure, and no chart.</summary>
        [Fact]
        public async Task Send_QuestionNamesOneFigure_CardHasOnlyThatFigure()
        {
            Script(OverviewRequest, "The diocese has forty parishes.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("How many parishes are there?"))).ResultData);

            var card = Assert.Single(reply.Visuals);
            Assert.Equal([("Parishes", 40)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Empty(card.Charts);
            Assert.Empty(card.Observations);
            Assert.Equal("Diocese Dashboard", card.Source);
        }

        /// <summary>An overview request keeps the full card, with the source.</summary>
        [Fact]
        public async Task Send_OverviewQuestion_KeepsTheFullCard()
        {
            Script(OverviewRequest, "The diocese has forty parishes.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("Give me an overview of the diocese"))).ResultData);

            var card = Assert.Single(reply.Visuals);
            Assert.Equal(["Parishes", "Pastors"], card.Kpis.Select(item => item.Label));
            Assert.Equal("Diocese Dashboard", card.Source);
        }

        /// <summary>After an overview answer the reply carries the follow-ups for the tools on offer (never the overview itself), and they are stored with the answer.</summary>
        [Fact]
        public async Task Send_OverviewAnswer_CarriesAndStoresFollowUps()
        {
            Script(OverviewRequest, "The diocese has forty parishes.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("Give me an overview of the diocese"))).ResultData);

            Assert.Equal(["Show the upcoming events", "Show the recent announcements"], reply.FollowUps);
            var stored = new AIChatMessageResult { Role = AIChatLimits.AssistantRole, ExtrasJson = _repository.Stored.Last().ExtrasJson };
            AIChatExtras.Apply(stored);
            Assert.Equal(reply.FollowUps, stored.FollowUps);
        }

        /// <summary>A refused answer (the rule engine replaced it) carries no follow-up.</summary>
        [Fact]
        public async Task Send_RefusedAnswer_HasNoFollowUps()
        {
            Script(OverviewRequest, "The key is sk-ant-abcdefghijklmnopqrstuvwxyz0123456789.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("Give me an overview of the diocese"))).ResultData);

            Assert.True(reply.IsRefused);
            Assert.Empty(reply.FollowUps);
        }

        /// <summary>An ordinary model answer (no tool ran) carries the page follow-ups: what can be done on this page and the system overview (first turn).</summary>
        [Fact]
        public async Task Send_OrdinaryAnswer_HasThePageFollowUps()
        {
            Script("The commissions are under Group Ministries.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message("Where are the commissions?"))).ResultData);

            Assert.Equal(["What can I do on this page?", "Give me an overview of the system"], reply.FollowUps);
        }
    }
}
