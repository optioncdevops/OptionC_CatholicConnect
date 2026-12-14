namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAIDataToolRepository: it answers the right check and the tool run with configured values, records every call and throws when told to. It never touches a database.
    /// </summary>
    public sealed class FakeAIDataToolRepository: IAIDataToolRepository
    {
        /// <summary>Gets or sets the features the role may read.</summary>
        public List<int> ReadableFeatures { get; set; } = [];

        /// <summary>Gets or sets the answer of a tool run.</summary>
        public AIDataToolResult Result { get; set; } = new() { Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 0 } };

        /// <summary>Gets or sets a value indicating whether the right check throws.</summary>
        public bool RightsThrow { get; set; }

        /// <summary>Gets or sets a value indicating whether the tool run throws.</summary>
        public bool RunThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether the audit write throws.</summary>
        public bool AuditThrows { get; set; }

        /// <summary>Gets or sets how long a tool run takes before it answers, so a timeout can be tested.</summary>
        public TimeSpan RunDelay { get; set; } = TimeSpan.Zero;

        /// <summary>Gets the right checks received.</summary>
        public List<AIDataToolRightsDTO> RightsRequests { get; } = [];

        /// <summary>Gets the tool runs received.</summary>
        public List<AIDataToolRunDTO> Runs { get; } = [];

        /// <summary>Gets the audit rows received.</summary>
        public List<AIDataToolAuditDTO> Audits { get; } = [];

        /// <summary>
        /// Records the request and returns the configured features.
        /// </summary>
        /// <param name="input">The right check.</param>
        /// <returns>The readable features.</returns>
        public Task<List<int>> GetDataToolReadableFeatureListAsync(AIDataToolRightsDTO input)
        {
            RightsRequests.Add(input);
            return RightsThrow ? throw new InvalidOperationException("rights") : Task.FromResult(ReadableFeatures);
        }

        /// <summary>
        /// Records the run and returns the configured result.
        /// </summary>
        /// <param name="input">The run.</param>
        /// <returns>The result.</returns>
        public async Task<AIDataToolResult> RunDataToolAsync(AIDataToolRunDTO input)
        {
            Runs.Add(input);
            if (RunDelay > TimeSpan.Zero)
            {
                await Task.Delay(RunDelay);
            }

            return RunThrows ? throw new InvalidOperationException("run") : Result;
        }

        /// <summary>
        /// Records the audit row.
        /// </summary>
        /// <param name="input">The audit row.</param>
        /// <returns>A new id.</returns>
        public Task<AIChatIdResult> AddDataToolAuditAsync(AIDataToolAuditDTO input)
        {
            Audits.Add(input);
            return AuditThrows ? throw new InvalidOperationException("audit") : Task.FromResult(new AIChatIdResult { Id = Audits.Count });
        }
    }

    /// <summary>
    /// A fake IAIDataToolService for the chat tests: it offers a configured list of tools (none by default), runs a tool with a configured result and records the audit requests.
    /// </summary>
    public sealed class FakeDataToolService: IAIDataToolService
    {
        /// <summary>Gets or sets the tools offered.</summary>
        public IReadOnlyList<AIDataToolDefinition> Offered { get; set; } = [];

        /// <summary>Gets or sets how the next runs end.</summary>
        public AIDataToolRunResult Run { get; set; } = new() { Status = AIDataToolRunStatus.Success, Result = new AIDataToolResult() };

        /// <summary>Gets the portals the offered tools were asked for.</summary>
        public List<string> OfferedRequests { get; } = [];

        /// <summary>Gets the tool requests run.</summary>
        public List<(string Portal, AIDataToolRequest Request)> Runs { get; } = [];

        /// <summary>Gets the audit requests received.</summary>
        public List<AIDataToolAuditRequest> Audits { get; } = [];

        /// <summary>
        /// Records the portal and returns the configured tools.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The offered tools.</returns>
        public Task<IReadOnlyList<AIDataToolDefinition>> GetOfferedToolsAsync(string portal)
        {
            OfferedRequests.Add(portal);
            return Task.FromResult(Offered);
        }

        /// <summary>
        /// Records the run and returns the configured result.
        /// </summary>
        /// <param name="portal">The portal.</param>
        /// <param name="request">The request.</param>
        /// <returns>The result.</returns>
        public Task<AIDataToolRunResult> RunToolAsync(string portal, AIDataToolRequest request)
        {
            Runs.Add((portal, request));
            return Task.FromResult(Run);
        }

        /// <summary>
        /// Records the audit request.
        /// </summary>
        /// <param name="request">The audit request.</param>
        /// <returns>A completed task.</returns>
        public Task RecordRunsAsync(AIDataToolAuditRequest request)
        {
            Audits.Add(request);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// A fake IAIDataAnswerService for the chat tests: it answers with a configured result and records the requests.
    /// </summary>
    public sealed class FakeDataAnswerService: IAIDataAnswerService
    {
        /// <summary>Gets or sets the result of the next run.</summary>
        public AIDataAnswerResult Result { get; set; } = new();

        /// <summary>Gets the requests received.</summary>
        public List<AIDataAnswerRequest> Requests { get; } = [];

        /// <summary>
        /// Records the request and returns the configured result.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The result.</returns>
        public Task<AIDataAnswerResult> RunAsync(AIDataAnswerRequest request)
        {
            Requests.Add(request);
            return Task.FromResult(Result);
        }
    }

    /// <summary>
    /// A fake IAIModelCallService that answers from a queue, one answer per call, and keeps a snapshot of every request (the prompt blocks and the turns as they were at the time of the call).
    /// </summary>
    public sealed class ScriptedModelCallService: IAIModelCallService
    {
        /// <summary>Gets the answers still to give, in order; the last one is repeated when the queue is empty.</summary>
        public Queue<AIAdapterResponse> Answers { get; } = new();

        /// <summary>Gets the snapshots of the requests received.</summary>
        public List<ModelCallSnapshot> Snapshots { get; } = [];

        /// <summary>
        /// Takes a snapshot of the request and returns the next answer.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The next answer.</returns>
        public Task<AIAdapterResponse> CallAsync(AIModelCallRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            Snapshots.Add(new ModelCallSnapshot { Blocks = [.. request.SystemBlocks.Select(block => block.Text)], Cache = [.. request.SystemBlocks.Select(block => block.CacheBreakpoint)], Turns = [.. request.Turns.Select(turn => (turn.Role, turn.Text))] });
            return Task.FromResult(Answers.Count > 1 ? Answers.Dequeue() : Answers.Peek());
        }
    }

    /// <summary>
    /// What a model call looked like when it was made: the prompt blocks, their cache flags and the turns.
    /// </summary>
    public sealed class ModelCallSnapshot
    {
        /// <summary>Gets or sets the texts of the system blocks.</summary>
        public List<string> Blocks { get; set; } = [];

        /// <summary>Gets or sets the cache flag of each block.</summary>
        public List<bool> Cache { get; set; } = [];

        /// <summary>Gets or sets the turns as role and text.</summary>
        public List<(int Role, string Text)> Turns { get; set; } = [];
    }
}
