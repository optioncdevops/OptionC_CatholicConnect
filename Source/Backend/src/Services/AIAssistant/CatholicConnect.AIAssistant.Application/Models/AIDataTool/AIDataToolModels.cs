namespace CatholicConnect.AIAssistant.Application.Models.AIDataTool
{
    /// <summary>
    /// How a data tool uses the search text argument.
    /// </summary>
    public enum AIDataToolSearchMode
    {
        /// <summary>The tool takes no search text.</summary>
        None = 0,

        /// <summary>The tool may be given a search text.</summary>
        Optional = 1,

        /// <summary>The tool needs a search text.</summary>
        Required = 2
    }

    /// <summary>
    /// The description of one data tool in the code registry (<c>AIDataToolCatalog</c>): the portal it belongs to, what it does in one line, the stored procedure that runs it, the page features whose Read right
    /// the user's role must hold (any one of them), and which arguments it takes. A tool exists only here: the model can name nothing else.
    /// </summary>
    public sealed class AIDataToolDefinition
    {
        /// <summary>Gets the tool code, the name the model uses (letters only).</summary>
        public required string Code { get; init; }

        /// <summary>Gets the portal the tool belongs to: diocese or parish.</summary>
        public required string Portal { get; init; }

        /// <summary>Gets the one-line purpose, in English, written for the model.</summary>
        public required string Description { get; init; }

        /// <summary>Gets the stored procedure that runs the tool (a constant of StoredProcedure.cs).</summary>
        public required string Procedure { get; init; }

        /// <summary>Gets the features of the portal whose Read right opens the tool: the role needs a right on any one of them (the same pages the portal shows the same data on).</summary>
        public required IReadOnlyList<int> FeatureIds { get; init; }

        /// <summary>Gets the default period of the tool, or null when the tool takes no period argument.</summary>
        public string? DefaultPeriod { get; init; }

        /// <summary>Gets how the tool uses the search text.</summary>
        public AIDataToolSearchMode Search { get; init; }

        /// <summary>Gets the route of the portal page that shows the same data (for example "/announcements"), or null: the answer then carries the menu path and a button to open that page, so the user can check the data there.</summary>
        public string? PageRoute { get; init; }

        /// <summary>Gets a value indicating whether the tool takes the limit argument (the number of rows wanted).</summary>
        public bool AcceptsLimit { get; init; }
    }

    /// <summary>
    /// A validated request for one data tool, parsed from the model's reply. Every value has been checked against the definition; the scope is not part of it (it always comes from the token).
    /// </summary>
    public sealed class AIDataToolRequest
    {
        /// <summary>Gets the tool the model asked for (a tool that is offered to the user).</summary>
        public required AIDataToolDefinition Tool { get; init; }

        /// <summary>Gets the period (today, week, month, next7 or next30), or null for the default of the tool.</summary>
        public string? Period { get; init; }

        /// <summary>Gets the number of rows wanted, or null for the maximum.</summary>
        public int? Limit { get; init; }

        /// <summary>Gets the search text, trimmed and checked, or null.</summary>
        public string? Search { get; init; }
    }

    /// <summary>
    /// What the parser found in a reply of the model.
    /// </summary>
    public enum AIDataToolParseKind
    {
        /// <summary>The reply is an ordinary answer: no tool request in it.</summary>
        NoRequest = 0,

        /// <summary>The reply holds one valid request for an offered tool.</summary>
        Request = 1,

        /// <summary>The reply looks like a tool request but cannot be used: nothing is run.</summary>
        Invalid = 2
    }

    /// <summary>
    /// The result of parsing a reply of the model.
    /// </summary>
    public sealed class AIDataToolParseResult
    {
        /// <summary>Gets what the reply is.</summary>
        public AIDataToolParseKind Kind { get; init; }

        /// <summary>Gets the valid request when <see cref="Kind"/> is Request; otherwise null.</summary>
        public AIDataToolRequest? Request { get; init; }

        /// <summary>Gets the reason code of an invalid request (<c>AIDataToolReasons</c>); empty otherwise.</summary>
        public string Reason { get; init; } = string.Empty;
    }

    /// <summary>
    /// How one tool run ended.
    /// </summary>
    public enum AIDataToolRunStatus
    {
        /// <summary>The tool ran and returned its rows (maybe none).</summary>
        Success = 1,

        /// <summary>The role of the user may not read this information (the right is checked again in the procedure).</summary>
        Denied = 2,

        /// <summary>The tool failed or took too long.</summary>
        Error = 3
    }

    /// <summary>
    /// What one tool run gave back to the chat.
    /// </summary>
    public sealed class AIDataToolRunResult
    {
        /// <summary>Gets or sets how the run ended.</summary>
        public AIDataToolRunStatus Status { get; set; }

        /// <summary>Gets or sets the header and rows of the tool; null when it was denied or failed.</summary>
        public AIDataToolResult? Result { get; set; }

        /// <summary>Gets or sets how long the run took, in milliseconds.</summary>
        public int DurationMs { get; set; }
    }

    /// <summary>
    /// The audit facts of one tool run: the tool code, how it ended, the rows and the duration. Never the data, an argument or a name.
    /// </summary>
    public sealed class AIDataToolRunRecord
    {
        /// <summary>Gets or sets the tool code.</summary>
        public string ToolCode { get; set; } = string.Empty;

        /// <summary>Gets or sets how the run ended.</summary>
        public AIDataToolRunStatus Status { get; set; }

        /// <summary>Gets or sets the number of rows the tool returned to the service.</summary>
        public int ResultRows { get; set; }

        /// <summary>Gets or sets how long the run took, in milliseconds.</summary>
        public int DurationMs { get; set; }
    }

    /// <summary>
    /// The audit request of the tool runs of one chat message.
    /// </summary>
    public sealed class AIDataToolAuditRequest
    {
        /// <summary>Gets or sets the AI account of the chat.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the portal: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the conversation, or null when it did not exist.</summary>
        public long? ConversationId { get; set; }

        /// <summary>Gets or sets the runs to record.</summary>
        public List<AIDataToolRunRecord> Runs { get; set; } = [];
    }

    /// <summary>
    /// What the chat needs to run one data answer: the model to call, the prompt blocks (with the place of the tools block) and the turns so far.
    /// </summary>
    public sealed class AIDataAnswerRequest
    {
        /// <summary>Gets or sets the portal: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the language of the standard texts: en or es.</summary>
        public string Language { get; set; } = AIChatMessages.English;

        /// <summary>Gets or sets the key to call with.</summary>
        public int CredentialId { get; set; }

        /// <summary>Gets or sets the model code.</summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the most tokens an answer may have.</summary>
        public int MaxOutputTokens { get; set; }

        /// <summary>Gets or sets the system prompt blocks; the block at <see cref="ToolsBlockIndex"/> is rewritten for every call.</summary>
        public List<AIPromptBlock> SystemBlocks { get; set; } = [];

        /// <summary>Gets or sets the index of the tools block in <see cref="SystemBlocks"/>.</summary>
        public int ToolsBlockIndex { get; set; }

        /// <summary>Gets or sets the conversation turns so far; the last is the user's message.</summary>
        public List<AIChatTurn> Turns { get; set; } = [];

        /// <summary>Gets or sets the tools offered to this user (already filtered by the rights).</summary>
        public IReadOnlyList<AIDataToolDefinition> Tools { get; set; } = [];

        /// <summary>Gets or sets the actions offered to this user (already filtered by the write rights); empty when none, and then the loop never reads a reply for an action.</summary>
        public IReadOnlyList<AIActionDefinition> Actions { get; set; } = [];

        /// <summary>Gets or sets the actions of the portal the user's role may not make (named in the actions block so the model can say so).</summary>
        public IReadOnlyList<AIActionDefinition> NotAllowedActions { get; set; } = [];

        /// <summary>Gets or sets the index of the actions block in <see cref="SystemBlocks"/>; used only when <see cref="Actions"/> is not empty.</summary>
        public int ActionsBlockIndex { get; set; }
    }

    /// <summary>
    /// What a data answer produced: every model call made (each is one usage row), the final call whose text is the answer, and the tool runs.
    /// </summary>
    public sealed class AIDataAnswerResult
    {
        /// <summary>Gets or sets every model call made for the message, in order.</summary>
        public List<AIAdapterResponse> Calls { get; set; } = [];

        /// <summary>Gets or sets the last call: its text is the answer (or the standard text that replaced an unusable tool request), its error is the failure.</summary>
        public AIAdapterResponse Final { get; set; } = new();

        /// <summary>Gets or sets the tool runs, for the audit.</summary>
        public List<AIDataToolRunRecord> Runs { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether a tool was run, or a tool request was refused, for this message: the answer then holds portal data and is neither counted nor sampled in the question statistics.</summary>
        public bool UsedTools { get; set; }

        /// <summary>Gets or sets the validated action request the model sent (a proposal to store as an approval card), or null. When set, the answer is the standard "prepared" text, never the model's own words.</summary>
        public AIActionRequest? Action { get; set; }

        /// <summary>Gets or sets a value indicating whether the model sent an action request that stayed unusable after it was sent back for the missing or wrong values: the final text is then the standard "could not prepare" text.</summary>
        public bool ActionFailed { get; set; }

        /// <summary>Gets or sets the valid choice the model offered (a question with two to four options), or null. When set, the final text is the question and the options go with the answer.</summary>
        public AIChoiceSetResult? Choices { get; set; }

        /// <summary>Gets or sets the action whose in-chat form the answer opens, or null: the model asked for an action that has a form but a required value was missing or wrong, so the user fills the form instead of typing the values. When set, the final text is the standard "fill in the form" text.</summary>
        public AIActionDefinition? FormAction { get; set; }

        /// <summary>Gets or sets the figure cards and charts built from the successful tool runs of the message (at most <see cref="AIVisualLimits.MaxCards"/>); empty when no run gave figures.</summary>
        public List<AIVisualCardResult> Visuals { get; set; } = [];
    }
}
