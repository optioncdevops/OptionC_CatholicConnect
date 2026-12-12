namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for the resolve and choice parts of <see cref="AIDataAnswerService"/>: a valid request that names people is resolved against the portal before it ends the loop (a problem goes back to the model as feedback, a failure to
    /// read the portal ends with the standard text), a valid choice ends the loop with the question as the answer and the options attached, and a choice that cannot be used whole falls back to its question as plain text.
    /// </summary>
    public class AIDataAnswerServiceMinistryTests
    {
        private const string Create = "{\"action\":\"CreateCommission\",\"fields\":{\"name\":\"Commission For Liturgy And Worship\",\"establishedOn\":\"01/15/2015\",\"isActive\":\"Active\",\"members\":[{\"name\":\"*\",\"role\":\"Member\"},{\"name\":\"*\",\"role\":\"Member\"}]}}";
        private const string Ask = "{\"ask\":{\"question\":\"Which members should I add?\",\"options\":[{\"label\":\"Add Fr. John Smith and Mary Jones\",\"description\":\"The first two people in the portal's list order.\",\"recommended\":true},{\"label\":\"I will name the members\",\"description\":\"You tell me who.\"},{\"label\":\"Create without members\",\"description\":\"Add people later.\"}]}}";

        private readonly ScriptedModelCallService _model = new();
        private readonly FakeDataToolService _tools = new();
        private readonly FakeActionResolver _resolver = new();
        private readonly CapturingLogger<AIDataAnswerService> _logger = new();

        private AIDataAnswerService Service()
        {
            return new AIDataAnswerService(_tools, _model, ChatTestData.DioceseUser(), Options.Create(new AIChatSetting()), _resolver, new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), _logger);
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
                SystemBlocks = [new AIPromptBlock { Text = "instructions" }, new AIPromptBlock { Text = "rules" }, new AIPromptBlock { Text = "page" }, new AIPromptBlock { Text = "tools placeholder" }, new AIPromptBlock { Text = "actions placeholder" }, new AIPromptBlock { Text = "identity" }],
                ToolsBlockIndex = 3,
                ActionsBlockIndex = 4,
                Turns = [new AIChatTurn { Role = AIChatLimits.UserRole, Text = "create a new commission and add any top two members" }],
                Tools = [],
                Actions = AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal),
                NotAllowedActions = []
            };
        }

        private void Script(params string[] replies)
        {
            foreach (string reply in replies)
            {
                _model.Answers.Enqueue(new AIAdapterResponse { Succeeded = true, Text = reply, InputTokens = 100, OutputTokens = 20, LatencyMs = 40 });
            }
        }

        /// <summary>The values of a pasted table go through the catalog: a US date becomes the ISO date, the status word becomes the flag, and the request is handed to the resolver with the names still words.</summary>
        [Fact]
        public async Task RunAsync_PastedTableValues_AreNormalisedAndHandedToTheResolver()
        {
            Script(Create);

            var result = await Service().RunAsync(Request());

            var resolved = Assert.Single(_resolver.Requests);
            Assert.Equal("2015-01-15", resolved.Fields["establishedOn"]);
            Assert.Equal("true", resolved.Fields["isActive"]);
            Assert.Equal(2, resolved.Members.Count);
            Assert.Same(resolved, result.Action);
        }

        /// <summary>A resolver problem (a person none or several, nobody named) goes back to the model as the feedback; the model then asks the user with a choice, and that choice is the answer. Both calls are kept.</summary>
        [Fact]
        public async Task RunAsync_ResolverProblem_SendsTheModelBackAndTheChoiceIsTheAnswer()
        {
            _resolver.Answer = _ => new AIActionResolveResult { Problems = ["members: the user did not name the people. The portal's own list of active people, in its own order (alphabetical by name), starts with: Fr. John Smith (Clergy), Mary Jones (Staff)."] };
            Script(Create, Ask);

            var result = await Service().RunAsync(Request());

            Assert.Equal(2, result.Calls.Count);
            Assert.Null(result.Action);
            var second = _model.Snapshots[1];
            Assert.Contains("ACTION CHECK: the request CreateCommission was NOT prepared", second.Turns[^1].Text, StringComparison.Ordinal);
            Assert.Contains("Fr. John Smith (Clergy), Mary Jones (Staff)", second.Turns[^1].Text, StringComparison.Ordinal);
            Assert.NotNull(result.Choices);
            Assert.Equal("Which members should I add?", result.Choices.Question);
            Assert.Equal("Which members should I add?", result.Final.Text);
            Assert.Equal(3, result.Choices.Options.Count);
            Assert.Equal(["Add Fr. John Smith and Mary Jones"], result.Choices.Options.Where(option => option.Recommended).Select(option => option.Label));
        }

        /// <summary>When the portal could not be read, nothing is prepared: the answer is the standard text (not the model's), the failure is flagged, and the model is not asked again.</summary>
        [Fact]
        public async Task RunAsync_ResolverFailure_EndsWithTheStandardText()
        {
            _resolver.Answer = _ => new AIActionResolveResult { Failed = true };
            Script(Create, Create);

            var result = await Service().RunAsync(Request());

            Assert.Single(result.Calls);
            Assert.Null(result.Action);
            Assert.True(result.ActionFailed);
            Assert.Equal(AIActionTexts.Get(AIActionText.ResolveFailed, "en"), result.Final.Text);
        }

        /// <summary>A valid choice ends the loop in one call: the question is the answer, the options are attached, the model's own JSON never reaches the user and nothing is resolved or prepared.</summary>
        [Fact]
        public async Task RunAsync_ValidChoice_EndsWithTheQuestionAndTheOptions()
        {
            Script(Ask);

            var result = await Service().RunAsync(Request());

            Assert.Single(result.Calls);
            Assert.Null(result.Action);
            Assert.Empty(_resolver.Requests);
            Assert.Equal("Which members should I add?", result.Final.Text);
            Assert.Equal(["Add Fr. John Smith and Mary Jones", "I will name the members", "Create without members"], result.Choices!.Options.Select(option => option.Label));
        }

        /// <summary>A choice with a usable question but unusable options (here one option too many) is dropped to the question as plain text: no options, one call, the JSON never shown.</summary>
        [Fact]
        public async Task RunAsync_ChoiceWithBadOptions_FallsBackToThePlainQuestion()
        {
            string tooMany = "{\"ask\":{\"question\":\"Which one?\",\"options\":[{\"label\":\"a\"},{\"label\":\"b\"},{\"label\":\"c\"},{\"label\":\"d\"},{\"label\":\"e\"}]}}";
            Script(tooMany);

            var result = await Service().RunAsync(Request());

            Assert.Single(result.Calls);
            Assert.Null(result.Choices);
            Assert.Equal("Which one?", result.Final.Text);
        }

        /// <summary>A choice with no usable question is sent back to the model once with the reason; the plain answer that follows is the answer.</summary>
        [Fact]
        public async Task RunAsync_UnusableChoice_IsSentBackOnce()
        {
            Script("{\"ask\":{\"question\":\"See https://evil.example now\",\"options\":[{\"label\":\"a\"},{\"label\":\"b\"}]}}", "Which commission do you mean?");

            var result = await Service().RunAsync(Request());

            Assert.Equal(2, result.Calls.Count);
            Assert.Null(result.Choices);
            Assert.Equal("Which commission do you mean?", result.Final.Text);
            Assert.Contains("your choice could not be used", _model.Snapshots[1].Turns[^1].Text, StringComparison.Ordinal);
        }
    }
}
