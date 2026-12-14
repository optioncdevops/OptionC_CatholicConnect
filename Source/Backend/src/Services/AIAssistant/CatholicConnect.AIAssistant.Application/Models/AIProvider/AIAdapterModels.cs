namespace CatholicConnect.AIAssistant.Application.Models.AIProvider
{
    /// <summary>
    /// Why a provider call did not give an answer, the one set of codes every adapter maps its errors to (design section 5, point 5).
    /// </summary>
    public enum AIAdapterError
    {
        /// <summary>No error: the call succeeded.</summary>
        None = 0,

        /// <summary>The provider refused the key (HTTP 401 only): the key is Invalid. A 403 is <see cref="Forbidden"/>, which leaves the key status as it is.</summary>
        AuthFailed = 1,

        /// <summary>The provider's rate limit or quota answered (HTTP 429).</summary>
        RateLimited = 2,

        /// <summary>The provider is down or overloaded (HTTP 5xx or a connection failure).</summary>
        Unavailable = 3,

        /// <summary>The call took longer than the timeout.</summary>
        Timeout = 4,

        /// <summary>The provider did not accept the request (HTTP 4xx other than the above, for example an unknown model).</summary>
        BadRequest = 5,

        /// <summary>The service has no adapter for the provider kind yet.</summary>
        NoAdapter = 6,

        /// <summary>The key could not be read: no master key, a damaged cipher text, no platform key value, or the key is not usable.</summary>
        KeyUnavailable = 7,

        /// <summary>The address of the provider is refused by OutboundUrlPolicy (not https, a private address, ...).</summary>
        UrlRefused = 8,

        /// <summary>Any other failure, including an answer that cannot be read.</summary>
        Other = 9,

        /// <summary>The provider answered HTTP 403: the key is known but not allowed this call (a plan, region or permission matter), so it is not proven invalid and its status stays as it is.</summary>
        Forbidden = 10
    }

    /// <summary>
    /// One block of the system prompt. A block with <see cref="CacheBreakpoint"/> is a stable prefix the provider may cache (Anthropic cache_control).
    /// </summary>
    public class AIPromptBlock
    {
        /// <summary>Gets or sets the text of the block.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the provider may cache the prompt up to and including this block.</summary>
        public bool CacheBreakpoint { get; set; }
    }

    /// <summary>
    /// The decision about prompt caching for one request, made by <c>AIPromptSizeEstimator.PlanCache</c>.
    /// </summary>
    public class AIPromptCachePlan
    {
        /// <summary>Gets or sets the estimated tokens of the whole stable start of the prompt.</summary>
        public int EstimatedPrefixTokens { get; set; }

        /// <summary>Gets or sets the number of blocks marked as a cache breakpoint (0, 1 or 2).</summary>
        public int BreakpointCount { get; set; }

        /// <summary>Gets a value indicating whether caching was skipped because the stable start is too small to be cached.</summary>
        public bool IsSkipped => BreakpointCount == 0;
    }

    /// <summary>
    /// One turn of a conversation sent to the model.
    /// </summary>
    public class AIChatTurn
    {
        /// <summary>Gets or sets the role: 1 user, 2 assistant.</summary>
        public int Role { get; set; }

        /// <summary>Gets or sets the text of the turn.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// What an adapter needs for one call. The key is the plain key and lives only for the call: never logged, never stored, never returned.
    /// </summary>
    public class AIAdapterRequest
    {
        /// <summary>Gets or sets the plain API key.</summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the base URL of the provider, or null for the public endpoint of the provider.</summary>
        public string? BaseUrl { get; set; }

        /// <summary>Gets or sets the model code (from the database, never invented here).</summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the most tokens the answer may have.</summary>
        public int MaxOutputTokens { get; set; }

        /// <summary>Gets or sets the system prompt blocks, in order.</summary>
        public List<AIPromptBlock> SystemBlocks { get; set; } = [];

        /// <summary>Gets or sets the conversation turns, in order; the first is a user turn.</summary>
        public List<AIChatTurn> Turns { get; set; } = [];
    }

    /// <summary>
    /// What an adapter returns: the text and the four normalized token counts, or the error.
    /// </summary>
    public class AIAdapterResponse
    {
        /// <summary>Gets or sets a value indicating whether the call succeeded.</summary>
        public bool Succeeded { get; set; }

        /// <summary>Gets or sets the error when the call did not succeed.</summary>
        public AIAdapterError Error { get; set; }

        /// <summary>Gets or sets the answer text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the input tokens (not counting the cached ones).</summary>
        public long InputTokens { get; set; }

        /// <summary>Gets or sets the output tokens.</summary>
        public long OutputTokens { get; set; }

        /// <summary>Gets or sets the tokens read from the provider cache.</summary>
        public long CacheReadTokens { get; set; }

        /// <summary>Gets or sets the tokens written to the provider cache.</summary>
        public long CacheWriteTokens { get; set; }

        /// <summary>Gets or sets how long the call took, in milliseconds.</summary>
        public int LatencyMs { get; set; }
    }

    /// <summary>
    /// What <c>AIAdapterTransport.SendAsync</c> got back from one HTTP call to a provider: the status, the (size-limited) body when the adapter needs it, and a transport error. Never holds the key or a header.
    /// </summary>
    public class AIAdapterHttpResult
    {
        /// <summary>Gets or sets the HTTP status code, or 0 when no answer arrived.</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets the transport error: None when an answer arrived (whatever its status), Timeout, or Unavailable.</summary>
        public AIAdapterError Error { get; set; }

        /// <summary>Gets or sets the body, read through the size limit; null when the answer had none worth reading or it was larger than AIChat:MaxResponseBytes (see <see cref="BodyTooLarge"/>).</summary>
        public byte[]? Body { get; set; }

        /// <summary>Gets or sets a short, cleaned piece of the provider's error text of a refused call (see <c>AIAdapterTransport.Redact</c>); empty for a success or when the body said nothing. For the server log only.</summary>
        public string ErrorSnippet { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the body was larger than the response limit and was not kept.</summary>
        public bool BodyTooLarge { get; set; }

        /// <summary>Gets or sets how long the call took, in milliseconds.</summary>
        public int LatencyMs { get; set; }

        /// <summary>Gets a value indicating whether the status is a 2xx success.</summary>
        public bool IsSuccessStatus => StatusCode is >= (int)HttpStatusCode.OK and < (int)HttpStatusCode.MultipleChoices;
    }

    /// <summary>
    /// The error text and error status a provider put in the JSON body of a refused call. Used only to tell a wrong key from another bad request; never logged, never returned to a user.
    /// </summary>
    public class AIAdapterErrorInfo
    {
        /// <summary>Gets or sets the provider's error message; empty when the body has none.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider's error status word (for example INVALID_ARGUMENT); empty when the body has none.</summary>
        public string Status { get; set; } = string.Empty;
    }
    /// <summary>
    /// A call by key id: the model call service reads and decrypts the key, picks the adapter by the provider kind and calls it.
    /// </summary>
    public class AIModelCallRequest
    {
        /// <summary>Gets or sets the key to call with (AIAssistant.ApiCredential.Id).</summary>
        public int CredentialId { get; set; }

        /// <summary>Gets or sets the model code.</summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the most tokens the answer may have.</summary>
        public int MaxOutputTokens { get; set; }

        /// <summary>Gets or sets a value indicating whether the call is allowed for a key that is not Active (a staff connection test).</summary>
        public bool IgnoreKeyStatus { get; set; }

        /// <summary>Gets or sets the system prompt blocks.</summary>
        public List<AIPromptBlock> SystemBlocks { get; set; } = [];

        /// <summary>Gets or sets the conversation turns.</summary>
        public List<AIChatTurn> Turns { get; set; } = [];
    }
}
