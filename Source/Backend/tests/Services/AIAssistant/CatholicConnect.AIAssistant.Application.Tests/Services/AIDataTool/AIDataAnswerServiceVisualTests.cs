namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for the figure cards of <see cref="AIDataAnswerService"/>: a successful run of a tool with figures adds a card the server built from the rows (never from the model's words), a denied or failed run adds none, and only
    /// the last cards of the message are kept.
    /// </summary>
    public class AIDataAnswerServiceVisualTests
    {
        private const string OverviewRequest = "{\"tool\":\"GetDioceseOverview\"}";
        private const string BishopRequest = "{\"tool\":\"GetBishopMessage\",\"args\":{}}";
        private const string EventsRequest = "{\"tool\":\"GetUpcomingEvents\"}";
        private const string BirthdaysRequest = "{\"tool\":\"GetBirthdays\"}";

        private readonly ScriptedModelCallService _model = new();
        private readonly FakeDataToolService _tools = new();

        private AIDataAnswerService Service()
        {
            return new AIDataAnswerService(_tools, _model, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting { DataToolMaxCallsPerMessage = 4 }), new FakeActionResolver(), TimeProvider.System, new CapturingLogger<AIDataAnswerService>());
        }

        private static AIDataAnswerRequest Request()
        {
            return new AIDataAnswerRequest
            {
                Portal = AIChatLimits.DiocesePortal,
                Language = "en",
                CredentialId = 9,
                ModelCode = "model-from-the-database",
                MaxOutputTokens = 1024,
                SystemBlocks = [new AIPromptBlock { Text = "instructions" }, new AIPromptBlock { Text = "rules" }, new AIPromptBlock { Text = "page" }, new AIPromptBlock { Text = "tools placeholder" }, new AIPromptBlock { Text = "identity" }],
                ToolsBlockIndex = 3,
                Turns = [new AIChatTurn { Role = AIChatLimits.UserRole, Text = "how big is the diocese" }],
                Tools = AIDataToolCatalog.ForPortal(AIChatLimits.DiocesePortal)
            };
        }

        private void Script(params string[] texts)
        {
            // The scripted model keeps its last answer in the queue, so every script starts from an empty one
            _model.Answers.Clear();
            foreach (string text in texts)
            {
                _model.Answers.Enqueue(new AIAdapterResponse { Succeeded = true, Text = text, InputTokens = 1, OutputTokens = 1 });
            }
        }

        private static AIDataToolRunResult Overview()
        {
            return new AIDataToolRunResult
            {
                Status = AIDataToolRunStatus.Success,
                Result = new AIDataToolResult
                {
                    Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 2 },
                    Rows = [new AIDataToolRowResult { Label = "Parishes", Number = 40 }, new AIDataToolRowResult { Label = "Pastors", Number = 55 }]
                }
            };
        }

        /// <summary>A successful overview run gives one card built from the rows, and the model's final words do not change it (the card has numbers only the tool returned).</summary>
        [Fact]
        public async Task RunAsync_OverviewRun_AddsACardFromTheRows()
        {
            Script(OverviewRequest, "The diocese has 9999 parishes.");
            _tools.Run = Overview();

            var result = await Service().RunAsync(Request());

            var card = Assert.Single(result.Visuals);
            Assert.Equal("Diocese Overview", card.Title);
            Assert.Equal([("Parishes", 40), ("Pastors", 55)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.DoesNotContain(card.Kpis, item => item.Value == 9999);
        }

        /// <summary>A denied run, a failed run and a tool with no card add nothing.</summary>
        [Fact]
        public async Task RunAsync_DeniedFailedOrNoCard_AddsNoCard()
        {
            Script(OverviewRequest, "done");
            _tools.Run = new AIDataToolRunResult { Status = AIDataToolRunStatus.Denied };
            Assert.Empty((await Service().RunAsync(Request())).Visuals);

            Script(OverviewRequest, "done");
            _tools.Run = new AIDataToolRunResult { Status = AIDataToolRunStatus.Error };
            Assert.Empty((await Service().RunAsync(Request())).Visuals);

            Script(BishopRequest, "done");
            _tools.Run = Overview();
            Assert.Empty((await Service().RunAsync(Request())).Visuals);
        }

        /// <summary>An ordinary answer with no tool run has no card.</summary>
        [Fact]
        public async Task RunAsync_NoTool_NoCard()
        {
            Script("Open the Families page.");

            Assert.Empty((await Service().RunAsync(Request())).Visuals);
        }

        /// <summary>Only the last cards of a message are kept (two): the first of three is dropped.</summary>
        [Fact]
        public async Task RunAsync_ThreeCards_KeepsTheLastTwo()
        {
            Script(OverviewRequest, EventsRequest, BirthdaysRequest, "done");
            _tools.Run = new AIDataToolRunResult
            {
                Status = AIDataToolRunStatus.Success,
                Result = new AIDataToolResult
                {
                    Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 5 },
                    Rows = [new AIDataToolRowResult { Label = "Parishes", Number = 40 }, new AIDataToolRowResult { Label = "Pastors", Number = 55 }]
                }
            };

            var result = await Service().RunAsync(Request());

            Assert.Equal(AIVisualLimits.MaxCards, result.Visuals.Count);
            Assert.Equal(["Upcoming Events", "Birthdays"], result.Visuals.Select(card => card.Title));
        }
    }
}
