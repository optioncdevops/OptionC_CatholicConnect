namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The settings of the portal chat and of the provider calls (section AIChat). Every value has a default, so the section may be left out. No secret lives here:
    /// a provider key is a client key stored encrypted in the database or a platform key in the section AIPlatformKeys (<see cref="AIPlatformKeySetting"/>).
    /// </summary>
    public class AIChatSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "AIChat";

        /// <summary>The name of the HttpClient the provider adapters use.</summary>
        public const string HttpClientName = "AIProvider";

        /// <summary>The generic client name sent as the User-Agent of every provider call (some provider gateways refuse a request that has none).</summary>
        public const string UserAgent = "CatholicConnect-AIAssistant/1.0";

        /// <summary>Gets or sets the most tokens a chat answer may have (a value of 1 or more; the default is 1024, the same as the platform setting MaxOutputTokens).</summary>
        public int MaxOutputTokens { get; set => field = value < 1 ? 1024 : value; } = 1024;

        /// <summary>
        /// Gets or sets how many earlier messages of a conversation are read for a new one (an even number keeps the turns paired; the default is 6, three exchanges: the newest in full and
        /// the two before it clipped, see <see cref="HistoryOlderMessageChars"/>; a value below 2 gives the default). The history is then compacted before it is sent
        /// (<c>AIChatHistoryCompactor</c>), so a larger value costs tokens only up to <see cref="HistoryMaxChars"/>.
        /// </summary>
        public int HistoryMessages { get; set => field = value < 2 ? 6 : value; } = 6;

        /// <summary>
        /// Gets or sets the longest an OLDER message of the history is when it is sent to the model, in characters (the newest exchange, the last user message and the last answer, is sent in
        /// full); a longer older message is clipped at a word boundary with a mark. The default is 300; a value below 50 gives the default.
        /// </summary>
        public int HistoryOlderMessageChars { get; set => field = value < 50 ? 300 : value; } = 300;

        /// <summary>
        /// Gets or sets the most characters the whole history may have when it is sent to the model; the oldest messages are dropped first until it fits (the newest exchange is never dropped or
        /// clipped, so it may exceed the budget alone). The default is 4000; a value below 200 gives the default.
        /// </summary>
        public int HistoryMaxChars { get; set => field = value < 200 ? 4000 : value; } = 4000;

        /// <summary>
        /// Gets or sets a value indicating whether the system prompt asks the model for short answers (the default is true). The line is part of the shared, cacheable start of the prompt, so
        /// changing it changes that prefix once for every user.
        /// </summary>
        public bool ConciseAnswers { get; set; } = true;

        /// <summary>
        /// Gets or sets the number of words the concise-answer line names as the usual longest answer (the default is 120; a value below 20 gives the default). It is a request to the model, not a
        /// cut: <see cref="MaxOutputTokens"/> stays the hard cap.
        /// </summary>
        public int ConciseWordLimit { get; set => field = value < 20 ? 120 : value; } = 120;

        /// <summary>
        /// Gets or sets the most chat messages one user may send to the MODEL in one UTC day (the default is 200; 0 turns the limit off; a negative value gives the default). A question answered from the
        /// FAQ costs no tokens and is not counted.
        /// </summary>
        public int MessagesPerUserPerDay { get; set => field = value < 0 ? 200 : value; } = 200;

        /// <summary>
        /// Gets or sets the most model calls one AI account (a diocese or a parish) may make in one UTC day, all its users together (the default is 2000; 0 turns the limit off; a negative value gives
        /// the default). A question answered from the FAQ is not counted.
        /// </summary>
        public int ModelCallsPerAccountPerDay { get; set => field = value < 0 ? 2000 : value; } = 2000;

        /// <summary>
        /// Gets or sets the fewest estimated tokens the stable start of the system prompt (the fixed instructions, the rules pack and the page pack) must have before the service asks the provider
        /// to cache it (the default is 1024, the usual provider minimum; a value below 1 gives the default). Below it the request carries no cache marker, because a cache write that can never be
        /// read is billed at a higher price on some providers.
        /// </summary>
        public int CacheMinPrefixTokens { get; set => field = value < 1 ? 1024 : value; } = 1024;

        /// <summary>Gets or sets how many messages the conversation read returns (the default is 500).</summary>
        public int ConversationMessages { get; set => field = value < 1 ? 500 : value; } = 500;

        /// <summary>
        /// Gets or sets the most tokens a connection test answer may have (the default is 256). It is a cap, not a cost: the test asks for one word. It is not tiny because a reasoning model (GLM, DeepSeek R1) spends
        /// part of the limit on hidden reasoning, and with 16 tokens a working key and model showed no answer and the test failed.
        /// </summary>
        public int ConnectionTestMaxTokens { get; set => field = value < 1 ? 256 : value; } = 256;

        /// <summary>Gets or sets the most tokens a staff test message answer may have (the default is 512; a cap, see <see cref="ConnectionTestMaxTokens"/>).</summary>
        public int TestMessageMaxTokens { get; set => field = value < 1 ? 512 : value; } = 512;

        /// <summary>
        /// Gets or sets the factor the answer limit is multiplied by for the ONE repeat of an OpenAI style call whose answer was cut by the limit before any visible text (the default is 4; a value below 1 gives the
        /// default; 1 turns the repeat off). See <see cref="TruncatedAnswerRetryMaxTokens"/>.
        /// </summary>
        public int TruncatedAnswerRetryFactor { get; set => field = value < 1 ? 4 : value; } = 4;

        /// <summary>Gets or sets the largest answer limit the repeat of a cut-short call may ask for (the default is 8192; a value below 1 gives the default).</summary>
        public int TruncatedAnswerRetryMaxTokens { get; set => field = value < 1 ? 8192 : value; } = 8192;

        /// <summary>Gets or sets how long a provider call may take, in seconds (the default is 60).</summary>
        public int RequestTimeoutSeconds { get; set => field = value < 1 ? 60 : value; } = 60;

        /// <summary>Gets or sets the largest provider answer the service reads, in bytes (the default is 1,000,000).</summary>
        public int MaxResponseBytes { get; set => field = value < 1 ? 1_000_000 : value; } = 1_000_000;

        /// <summary>Gets or sets the public endpoint of Anthropic, used when the provider or the key names no base URL (https only, a public address only).</summary>
        public string AnthropicBaseUrl { get; set => field = string.IsNullOrWhiteSpace(value) ? "https://api.anthropic.com" : value.Trim(); } = "https://api.anthropic.com";

        /// <summary>Gets or sets the value of the anthropic-version header (the default is 2023-06-01).</summary>
        public string AnthropicVersion { get; set => field = string.IsNullOrWhiteSpace(value) ? "2023-06-01" : value.Trim(); } = "2023-06-01";

        /// <summary>
        /// Gets or sets the most chat messages one user may have in flight at the same moment (the default is 1: a second message is refused with 429 until the first has its answer).
        /// A value below 1 gives the default.
        /// </summary>
        public int MaxConcurrentSendsPerUser { get; set => field = value < 1 ? 1 : value; } = 1;

        /// <summary>Gets or sets the most chat messages one user may send in one minute (the default is 20; a value below 1 gives the default).</summary>
        public int SendsPerMinutePerUser { get; set => field = value < 1 ? 20 : value; } = 20;

        /// <summary>Gets or sets the most conversations one user may start in one minute (the default is 10; a value below 1 gives the default).</summary>
        public int ConversationStartsPerMinutePerUser { get; set => field = value < 1 ? 10 : value; } = 10;

        /// <summary>
        /// Gets or sets the hosts, by provider kind name (Anthropic, OpenAI, Gemini), that a provider of that kind may call IN ADDITION to the official host of the kind that the code knows
        /// (api.anthropic.com, api.openai.com, generativelanguage.googleapis.com). Staff cannot widen it from the database or the page: only this setting does, for example for a company proxy.
        /// A host is a bare name, with no scheme and no port. An OpenAI compatible provider (kind 4) is not pinned: it is the one kind that may be local.
        /// </summary>
        public Dictionary<string, string[]> AllowedProviderHosts
        {
            get;
            set => field = (value ?? []).ToDictionary(item => item.Key.Trim(), item => (item.Value ?? []).Select(host => host.Trim().TrimEnd('.').ToLowerInvariant()).Where(host => host.Length > 0).Distinct().ToArray(), StringComparer.OrdinalIgnoreCase);
        } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets the hosts an assistant reply may link to (published hosts of the portals, bare names with no scheme). The default is none: a reply that holds any web address, www
        /// address or markdown link to another host is replaced by the standard "pages of the portal menu only" text (rule CATALOG_ONLY).
        /// </summary>
        public string[] AllowedReplyHosts { get; set => field = (value ?? []).Select(host => host.Trim().TrimEnd('.').ToLowerInvariant()).Where(host => host.Length > 0).Distinct().ToArray(); } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the chat answers a question that matches an Active FAQ entry from the database, with no model call and no model tokens (the default is true).
        /// Switching it off sends every question to the model; the question statistics are controlled by <see cref="QuestionStatEnabled"/>.
        /// </summary>
        public bool FaqEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the lowest keyword overlap (the Jaccard similarity of two FOLDED keyword sets, see AIFaqMatcher.FoldedSimilarity: stems, word families and no fillers; above 0 and at most 1) that counts as the same question when no phrase matches exactly (the default is
        /// 0.75, measured on the curated FAQ of both portals: 0.85 found about 14% of re-worded questions and 0.75 about 22 to 25%, each with at most 0.5% answered from the wrong entry of the page; a value outside that range gives the default).
        /// </summary>
        public double FaqSimilarityThreshold { get; set => field = double.IsNaN(value) || value <= 0 || value > 1 ? 0.75 : value; } = 0.75;

        /// <summary>
        /// Gets or sets the fewest keywords (words that are not stop words) a question needs for the keyword-overlap match; a shorter question can only match a phrase exactly (the default is 2;
        /// a value below 1 gives the default).
        /// </summary>
        public int FaqMinTokens { get; set => field = value < 1 ? 2 : value; } = 2;

        /// <summary>
        /// Gets or sets the most Active phrases the keyword-overlap match reads from the database for one question, the phrases of the page first and the most used entries first (the default is 200;
        /// a value below 1 gives the default and a value above 1000 gives 1000).
        /// </summary>
        public int FaqMaxCandidates { get; set => field = value < 1 ? 200 : Math.Min(value, 1000); } = 200;

        /// <summary>
        /// Gets or sets the model tokens one answer from the FAQ is estimated to save when its entry names no estimate (the default is 600; a value below 1 gives the default).
        /// </summary>
        public int FaqEstimatedTokensPerAnswer { get; set => field = value < 1 ? 600 : value; } = 600;

        /// <summary>
        /// Gets or sets how long the in-memory list of organization names is kept before it is read from the database again, in minutes (the default is 5; a value below 1 gives the default and a value
        /// above 1440 gives 1440). The list is the one check that keeps every diocese, parish, congregation, province and seminary name out of a FAQ answer, a question statistic and its sample; a new
        /// organization is known to the check at the latest after this many minutes.
        /// </summary>
        public int FaqTenantNamesCacheMinutes { get; set => field = value < 1 ? 5 : Math.Min(value, 1440); } = 5;

        /// <summary>
        /// Gets or sets the most answers from the FAQ one user receives in one UTC day (the default is 300; 0 turns the limit off; a negative value gives the default). Past it the user's messages are no
        /// longer served from the FAQ and go the normal model path, which has its own per-day limits. It bounds the usage rows a single account can create (a FAQ answer writes one), so it is counted
        /// with one indexed read, and only when an entry was found and the limit is above 0.
        /// </summary>
        public int FaqAnswersPerUserPerDay { get; set => field = value < 0 ? 300 : value; } = 300;

        /// <summary>
        /// Gets or sets a value indicating whether the chat counts the questions asked (the top questions staff turn into FAQ entries; the default is true). A statistic never blocks or fails the chat.
        /// </summary>
        public bool QuestionStatEnabled { get; set; } = true;

        /// <summary>The fewest times a question must have been asked before the automatic FAQ job may make an entry of it (the lowest value of <see cref="FaqAutoLearnMinAsks"/>).</summary>
        public const int FaqAutoLearnMinAsksMin = 2;

        /// <summary>The most times a question may be required to be asked by <see cref="FaqAutoLearnMinAsks"/>.</summary>
        public const int FaqAutoLearnMinAsksMax = 1000;

        /// <summary>The fewest thumbs up that make a question a candidate of the automatic FAQ job on thumbs alone (the lowest value of <see cref="FaqLearnMinThumbsUp"/>).</summary>
        public const int FaqLearnMinThumbsUpMin = 1;

        /// <summary>The most thumbs up <see cref="FaqLearnMinThumbsUp"/> may require.</summary>
        public const int FaqLearnMinThumbsUpMax = 50;

        /// <summary>The shortest wait between two runs of the automatic FAQ job, in minutes (the lowest value of <see cref="FaqAutoLearnIntervalMinutes"/>).</summary>
        public const int FaqAutoLearnIntervalMin = 5;

        /// <summary>The longest wait between two runs of the automatic FAQ job, in minutes: one day.</summary>
        public const int FaqAutoLearnIntervalMax = 1440;

        /// <summary>The most questions one run of the automatic FAQ job handles (the highest value of <see cref="FaqAutoLearnBatchSize"/>).</summary>
        public const int FaqAutoLearnBatchMax = 100;

        /// <summary>
        /// Gets or sets a value indicating whether the automatic FAQ job runs (the default is true): it makes a FAQ entry of a question that was asked often enough, with the sample answer the model gave,
        /// screens it like a staff-written answer and activates it, with no human step. Off, only staff make entries from the Top Questions list. The job also does nothing while
        /// <see cref="QuestionStatEnabled"/> or <see cref="FaqEnabled"/> is off (there is nothing to learn from, or nothing would answer from the entry).
        /// </summary>
        public bool FaqAutoLearnEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets how many times a question must have been asked before the automatic FAQ job makes an entry of it (the default is 3; a value below 2 gives the default and a value above 1000 gives 1000).
        /// </summary>
        public int FaqAutoLearnMinAsks { get; set => field = value < FaqAutoLearnMinAsksMin ? 3 : Math.Min(value, FaqAutoLearnMinAsksMax); } = 3;

        /// <summary>
        /// Gets or sets how many thumbs up make a question a candidate of the automatic FAQ job even when it was asked fewer than <see cref="FaqAutoLearnMinAsks"/> times (the default is 2; a value below 1 gives
        /// the default and a value above 50 gives 50). The thumbs up must also outnumber the thumbs down; a question with more thumbs down than up is never learned by the job.
        /// </summary>
        public int FaqLearnMinThumbsUp { get; set => field = value < FaqLearnMinThumbsUpMin ? 2 : Math.Min(value, FaqLearnMinThumbsUpMax); } = 2;

        /// <summary>
        /// Gets or sets the minutes the automatic FAQ job waits between two runs (the default is 30; a value below 5 gives the default and a value above 1440 gives 1440).
        /// </summary>
        public int FaqAutoLearnIntervalMinutes { get; set => field = value < FaqAutoLearnIntervalMin ? 30 : Math.Min(value, FaqAutoLearnIntervalMax); } = 30;

        /// <summary>
        /// Gets or sets the most questions one run of the automatic FAQ job handles (the default is 20; a value below 1 gives the default and a value above 100 gives 100). What is left is handled by the next run.
        /// </summary>
        public int FaqAutoLearnBatchSize { get; set => field = value < 1 ? 20 : Math.Min(value, FaqAutoLearnBatchMax); } = 20;

        /// <summary>The fewest rows a data tool may return in one call (the lowest value of <see cref="DataToolMaxRows"/>).</summary>
        public const int DataToolRowsMin = 1;

        /// <summary>The most rows a data tool may return in one call (the highest value of <see cref="DataToolMaxRows"/>; the stored procedures cap at the same number).</summary>
        public const int DataToolRowsMax = 50;

        /// <summary>The fewest tool calls one message may make (the lowest value of <see cref="DataToolMaxCallsPerMessage"/>).</summary>
        public const int DataToolCallsMin = 1;

        /// <summary>The most tool calls one message may make (the highest value of <see cref="DataToolMaxCallsPerMessage"/>).</summary>
        public const int DataToolCallsMax = 3;

        /// <summary>The fewest seconds a data tool may take (the lowest value of <see cref="DataToolTimeoutSeconds"/>).</summary>
        public const int DataToolTimeoutMin = 1;

        /// <summary>The most seconds a data tool may take (the highest value of <see cref="DataToolTimeoutSeconds"/>).</summary>
        public const int DataToolTimeoutMax = 30;

        /// <summary>
        /// Gets or sets a value indicating whether the chat answers with DATA of the signed-in diocese or parish through the curated, read-only data tools (the default is true). Off, the chat behaves exactly as
        /// before: no tool is offered, the prompt is unchanged and nothing is read from the portals' data.
        /// </summary>
        public bool DataAnswersEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the most rows one data tool returns to the model (from 1 to 50; the default is 20; a value below 1 gives the default and a value above 50 gives 50). The tool result also says the real
        /// total, so the answer can say "and N more".
        /// </summary>
        public int DataToolMaxRows { get; set => field = value < DataToolRowsMin ? 20 : Math.Min(value, DataToolRowsMax); } = 20;

        /// <summary>
        /// Gets or sets the most data tool calls one chat message may make (from 1 to 3; the default is 2; a value below 1 gives the default and a value above 3 gives 3). Every call is one more model call,
        /// counted in the usage and in the daily limits like any other.
        /// </summary>
        public int DataToolMaxCallsPerMessage { get; set => field = value < DataToolCallsMin ? 2 : Math.Min(value, DataToolCallsMax); } = 2;

        /// <summary>
        /// Gets or sets how long the service waits for one data tool, in seconds (from 1 to 30; the default is 10; a value below 1 gives the default and a value above 30 gives 30). A tool that takes longer is
        /// answered as a failed lookup.
        /// </summary>
        public int DataToolTimeoutSeconds { get; set => field = value < DataToolTimeoutMin ? 10 : Math.Min(value, DataToolTimeoutMax); } = 10;

        /// <summary>The fewest minutes a proposed change may wait for the user (the lowest value of <see cref="ActionApprovalMinutes"/>).</summary>
        public const int ActionApprovalMinutesMin = 1;

        /// <summary>The most minutes a proposed change may wait for the user (the highest value of <see cref="ActionApprovalMinutes"/>).</summary>
        public const int ActionApprovalMinutesMax = 120;

        /// <summary>The fewest seconds the portal API may take to answer an approved change (the lowest value of <see cref="ActionTimeoutSeconds"/>).</summary>
        public const int ActionTimeoutMin = 1;

        /// <summary>The most seconds the portal API may take to answer an approved change (the highest value of <see cref="ActionTimeoutSeconds"/>).</summary>
        public const int ActionTimeoutMax = 60;

        /// <summary>
        /// Gets or sets a value indicating whether the chat may PROPOSE changes (create an announcement, add a vicariate) that the user approves on a card and that then go through the real portal API with the user's own
        /// token (the default is false: writes are the riskier feature, so Acutis staff switch it on). Off, or with no portal API address configured, no action is offered and the chat behaves exactly as before.
        /// </summary>
        public bool ActionsEnabled { get; set; }

        /// <summary>
        /// Gets or sets how long a proposed change can be approved, in minutes (from 1 to 120; the default is 15; a value below 1 gives the default and a value above 120 gives 120). After that the card is expired and
        /// nothing is written.
        /// </summary>
        public int ActionApprovalMinutes { get; set => field = value < ActionApprovalMinutesMin ? 15 : Math.Min(value, ActionApprovalMinutesMax); } = 15;

        /// <summary>
        /// Gets or sets how long the service waits for the portal API to answer an approved change, in seconds (from 1 to 60; the default is 20; a value below 1 gives the default and a value above 60 gives 60). A change
        /// that gets no answer is shown as failed with a request to check the page, and is never sent again.
        /// </summary>
        public int ActionTimeoutSeconds { get; set => field = value < ActionTimeoutMin ? 20 : Math.Min(value, ActionTimeoutMax); } = 20;
    }

    /// <summary>
    /// The fixed addresses of the Diocese and Parish APIs that an approved change is sent to (section AIPortalApi). They are deployment values: set to the GATEWAY address of the portal (the gateway origin plus its /diocese or /parish prefix, never a service port) in appsettings.Development.json and appsettings.Pilot.json and left
    /// empty in Staging and Live until the deployment provides the gateway domain; they can be changed by nobody in the portal, in the database or by the model (no server-side request forgery): the service never builds an
    /// address from anything a person or the model wrote, only appends the fixed route of a catalog action to the address of the portal of the token.
    /// </summary>
    public class AIPortalApiSetting
    {
        /// <summary>The name of the configuration section.</summary>
        public const string SectionName = "AIPortalApi";

        /// <summary>The name of the HTTP client of the approved changes: it never follows a redirect and has its own timeout.</summary>
        public const string HttpClientName = "AIPortalApi";

        /// <summary>The most bytes of an answer of the portal API that are read.</summary>
        public const int MaxResponseBytes = 65536;

        /// <summary>Gets or sets the address of the Diocese API (the gateway address, for example https://localhost:5080/diocese); empty means the Diocese actions are not available.</summary>
        public string DioceseBaseUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>Gets or sets the address of the Parish API (the gateway address, for example https://localhost:5080/parish); empty means the Parish actions are not available.</summary>
        public string ParishBaseUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Returns the address of the API of one portal, or null when it is not configured or is not a plain http or https address (no user name, query or fragment).
        /// </summary>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The address that ends with a slash; null when the portal is unknown or the value is empty or unusable.</returns>
        public Uri? GetBaseUri(string? portal)
        {
            string value = portal switch
            {
                AIChatLimits.DiocesePortal => DioceseBaseUrl,
                AIChatLimits.ParishPortal => ParishBaseUrl,
                _ => string.Empty
            };
            if (!Uri.TryCreate(value.EndsWith('/') ? value : value + "/", UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            {
                return null;
            }

            return uri;
        }
    }

    /// <summary>
    /// The platform keys: the value of a platform key (the key OptionC buys). The database holds only the NAME of the entry (AIAssistant.ApiCredential.KeyRef); the value is read here by
    /// that name. The values are secrets and are NEVER committed: no appsettings file has this section. Supply them from user secrets
    /// (<c>dotnet user-secrets set "AIPlatformKeys:Keys:{KeyRef}" "..."</c> from the API project folder) or from the environment variable <c>AIPlatformKeys__Keys__{KeyRef}</c>.
    /// </summary>
    public class AIPlatformKeySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "AIPlatformKeys";

        /// <summary>Gets or sets the platform key values by the name stored in the database (case does not matter).</summary>
        public Dictionary<string, string> Keys { get; set => field = new Dictionary<string, string>(value ?? [], StringComparer.OrdinalIgnoreCase); } = new(StringComparer.OrdinalIgnoreCase);
    }
}
