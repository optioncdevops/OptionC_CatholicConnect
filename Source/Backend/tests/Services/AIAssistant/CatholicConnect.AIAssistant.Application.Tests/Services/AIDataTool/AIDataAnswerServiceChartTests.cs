namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for the chart asked for by the user in <see cref="AIDataAnswerService"/>: the server reads the user's own message, adds the timeline chart to the card of an events run, and when the user asked for a chart and none
    /// could be drawn it adds one standard sentence to the answer. Without the request nothing changes.
    /// </summary>
    public class AIDataAnswerServiceChartTests
    {
        private const string EventsRequest = "{\"tool\":\"GetUpcomingEvents\"}";
        private const string OverviewRequest = "{\"tool\":\"GetDioceseOverview\"}";
        private const string BishopRequest = "{\"tool\":\"GetBishopMessage\",\"args\":{}}";

        private readonly ScriptedModelCallService _model = new();
        private readonly FakeDataToolService _tools = new();

        private AIDataAnswerService Service()
        {
            return new AIDataAnswerService(_tools, _model, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting { DataToolMaxCallsPerMessage = 4 }), new FakeActionResolver(), TimeProvider.System, new CapturingLogger<AIDataAnswerService>());
        }

        private static AIDataAnswerRequest Request(string question, string language = "en")
        {
            return new AIDataAnswerRequest
            {
                Portal = AIChatLimits.DiocesePortal,
                Language = language,
                CredentialId = 9,
                ModelCode = "model-from-the-database",
                MaxOutputTokens = 1024,
                SystemBlocks = [new AIPromptBlock { Text = "instructions" }, new AIPromptBlock { Text = "rules" }, new AIPromptBlock { Text = "page" }, new AIPromptBlock { Text = "tools placeholder" }, new AIPromptBlock { Text = "identity" }],
                ToolsBlockIndex = 3,
                Turns = [new AIChatTurn { Role = AIChatLimits.UserRole, Text = question }],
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

        private static AIDataToolRunResult EventsWeek(int total)
        {
            var start = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Unspecified);
            return new AIDataToolRunResult
            {
                Status = AIDataToolRunStatus.Success,
                Result = new AIDataToolResult
                {
                    Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = total, PeriodStart = start, PeriodEnd = start.AddDays(6) },
                    Rows = [new AIDataToolRowResult { Label = "Mass", OnDate = start }, new AIDataToolRowResult { Label = "Talk", OnDate = start.AddDays(2) }]
                }
            };
        }

        /// <summary>When the user asks for a chart, the card of the events run carries the per-day chart, and the answer text is left as the model wrote it.</summary>
        [Fact]
        public async Task RunAsync_ChartAsked_AddsTheTimelineToTheCard()
        {
            Script(EventsRequest, "Two events this week.");
            _tools.Run = EventsWeek(2);

            var result = await Service().RunAsync(Request("show me a chart of the events this week"));

            var card = Assert.Single(result.Visuals);
            var chart = Assert.Single(card.Charts);
            Assert.Equal("Events By Day", chart.Title);
            Assert.Equal(2, chart.Bars.Sum(bar => bar.Value));
            Assert.Equal("Two events this week.", result.Final.Text);
        }

        /// <summary>Without a chart word in the user's message the card has no timeline chart and the answer is not changed.</summary>
        [Fact]
        public async Task RunAsync_ChartNotAsked_NoTimelineAndNoNote()
        {
            Script(EventsRequest, "Two events this week.");
            _tools.Run = EventsWeek(2);

            var result = await Service().RunAsync(Request("what events are there this week"));

            Assert.Empty(Assert.Single(result.Visuals).Charts);
            Assert.Equal("Two events this week.", result.Final.Text);
        }

        /// <summary>When a chart was asked for and the rows are not complete, the card stays and the answer gets the standard sentence, in the language of the chat.</summary>
        [Fact]
        public async Task RunAsync_ChartAskedButRowsIncomplete_AddsTheNote()
        {
            Script(EventsRequest, "Two of the nine events.");
            _tools.Run = EventsWeek(9);

            var result = await Service().RunAsync(Request("grafico de los eventos", "es"));

            Assert.Empty(Assert.Single(result.Visuals).Charts);
            Assert.Equal("Two of the nine events.\n\nNo pude dibujar un gráfico para esta respuesta.", result.Final.Text);
        }

        /// <summary>A chart asked for over an overview is the bar chart the overview card already has: no note is added.</summary>
        [Fact]
        public async Task RunAsync_ChartAskedOfAnOverview_NoNote()
        {
            Script(OverviewRequest, "The diocese in numbers.");
            _tools.Run = new AIDataToolRunResult
            {
                Status = AIDataToolRunStatus.Success,
                Result = new AIDataToolResult
                {
                    Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 3 },
                    Rows = [new AIDataToolRowResult { Label = "Pastors", Number = 55 }, new AIDataToolRowResult { Label = "Staff", Number = 12 }, new AIDataToolRowResult { Label = "Parishes", Number = 40 }]
                }
            };

            var result = await Service().RunAsync(Request("chart of the diocese"));

            Assert.NotEmpty(Assert.Single(result.Visuals).Charts);
            Assert.Equal("The diocese in numbers.", result.Final.Text);
        }

        /// <summary>A chart asked for when no data was read (an ordinary answer, a denied tool) gets no note: there was nothing to draw it from.</summary>
        [Fact]
        public async Task RunAsync_ChartAskedNoDataRead_NoNote()
        {
            Script("Open the Parishes page.");
            var plain = await Service().RunAsync(Request("a chart of the parishes"));
            Assert.Equal("Open the Parishes page.", plain.Final.Text);

            Script(BishopRequest, "You have no access.");
            _tools.Run = new AIDataToolRunResult { Status = AIDataToolRunStatus.Denied };
            var denied = await Service().RunAsync(Request("a chart of the bishop message"));
            Assert.Equal("You have no access.", denied.Final.Text);
        }
    }
}
