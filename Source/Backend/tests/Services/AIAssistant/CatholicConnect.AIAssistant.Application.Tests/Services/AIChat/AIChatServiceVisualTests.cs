namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for the figure cards in the reply of <see cref="AIChatService"/>: a data answer built from an overview run carries the card the server built from the rows, an answer the rule engine replaces carries none, an
    /// ordinary answer carries none, and the card is never stored in the conversation.
    /// </summary>
    public class AIChatServiceVisualTests
    {
        private const string OverviewRequest = "{\"tool\":\"GetDioceseOverview\"}";

        private readonly FakeNavigationService _navigation = new();
        private readonly FakeAIChatRepository _repository = new();
        private readonly FakeAIModelCallRepository _calls = new();
        private readonly ScriptedModelCallService _scripted = new();
        private readonly FakeAIFaqChatService _faq = new();
        private readonly FakeDataToolService _tools = new();

        /// <summary>Starts every test with a Diocese portal account and the overview tool on offer.</summary>
        public AIChatServiceVisualTests()
        {
            _repository.Access!.AccountParishId = null;
            _tools.Offered = [.. AIDataToolCatalog.ForPortal(AIChatLimits.DiocesePortal).Where(tool => tool.Code == "GetDioceseOverview")];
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

        private static AIChatMessageDTO Message()
        {
            return new AIChatMessageDTO { Message = "give me an overview of the diocese", RoutePath = "/dashboard" };
        }

        /// <summary>A data answer from the overview tool carries the card built from the rows, and the card is not stored with the messages.</summary>
        [Fact]
        public async Task Send_OverviewAnswer_CarriesTheCard()
        {
            Script(OverviewRequest, "The diocese has forty parishes and fifty-five pastors.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.False(reply.IsRefused);
            var card = Assert.Single(reply.Visuals);
            Assert.Equal("Diocese Overview", card.Title);
            Assert.Equal([("Parishes", 40), ("Pastors", 55)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.DoesNotContain(_repository.Stored, stored => stored.Content.Contains("Diocese Overview", StringComparison.Ordinal));
        }

        /// <summary>An answer the rule engine replaces (a secret) carries no card, even though the tool ran.</summary>
        [Fact]
        public async Task Send_ReplacedAnswer_CarriesNoCard()
        {
            Script(OverviewRequest, "The key is sk-ant-abcdefghijklmnopqrstuvwxyz0123456789.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.True(reply.IsRefused);
            Assert.Empty(reply.Visuals);
        }

        /// <summary>An ordinary answer (no tool run) carries no card.</summary>
        [Fact]
        public async Task Send_OrdinaryAnswer_CarriesNoCard()
        {
            Script("Open the Dashboard page to see it.");

            var reply = Assert.IsType<AIChatReplyResult>((await Service().SendAIChatMessageAsync(Message())).ResultData);

            Assert.Empty(reply.Visuals);
        }

        /// <summary>A data answer asks for the card of the page that shows the same data (the dashboard for the overview), by route and an answer with no data keeps the ordinary reply lookup.</summary>
        [Fact]
        public async Task Send_OverviewAnswer_AsksForTheNavigationOfTheDataPage()
        {
            Script(OverviewRequest, "The diocese has forty parishes and fifty-five pastors.");

            await Service().SendAIChatMessageAsync(Message());

            var routes = Assert.Single(_navigation.RouteRequests);
            Assert.Equal(["/"], routes);
            Assert.Empty(_navigation.Replies);
        }

        /// <summary>The cards are stored with the assistant message, so a refresh shows them again; a plain answer stores no extras.</summary>
        [Fact]
        public async Task Send_OverviewAnswer_StoresTheCardsWithTheAnswer()
        {
            Script(OverviewRequest, "The diocese has forty parishes and fifty-five pastors.");

            await Service().SendAIChatMessageAsync(Message());

            var stored = _repository.Stored.Single(item => item.Role == AIChatLimits.AssistantRole);
            Assert.Contains("\"visuals\"", stored.ExtrasJson, StringComparison.Ordinal);
            Assert.Contains("Diocese Overview", stored.ExtrasJson, StringComparison.Ordinal);
        }
    }
}
