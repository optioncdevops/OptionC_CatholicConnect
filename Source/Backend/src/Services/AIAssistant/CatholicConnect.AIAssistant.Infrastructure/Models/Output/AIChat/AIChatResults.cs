namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIChat
{
    /// <summary>
    /// The full answer of usp_Access_Resolve and usp_Access_ResolveAccount (the first result set): the portal fields of AIAssistantResult plus the account, key, provider and model the
    /// call would use. Used by the service only; the client never gets it.
    /// </summary>
    public class AIChatAccessResult: AIAssistantResult
    {
        /// <summary>Gets or sets the AI account, or null when there is none.</summary>
        public int? AccountId { get; set; }

        /// <summary>Gets or sets the diocese of the account.</summary>
        public int? AccountDioceseId { get; set; }

        /// <summary>Gets or sets the parish of the account, or null for a diocese account.</summary>
        public int? AccountParishId { get; set; }

        /// <summary>Gets or sets the tone text of the account.</summary>
        public string? Tone { get; set; }

        /// <summary>Gets or sets the English "contact OptionC" text of the account.</summary>
        public string? SupportContactTextEn { get; set; }

        /// <summary>Gets or sets the Spanish "contact OptionC" text of the account.</summary>
        public string? SupportContactTextEs { get; set; }

        /// <summary>Gets or sets the key that serves the account.</summary>
        public int? CredentialId { get; set; }

        /// <summary>Gets or sets the key source: 1 platform, 2 client.</summary>
        public int? KeySource { get; set; }

        /// <summary>Gets or sets the provider of the key.</summary>
        public int? ProviderId { get; set; }

        /// <summary>Gets or sets the provider code.</summary>
        public string? ProviderCode { get; set; }

        /// <summary>Gets or sets the provider kind: 1 Anthropic, 2 OpenAI, 3 Gemini, 4 OpenAICompatible.</summary>
        public int? ProviderKind { get; set; }

        /// <summary>Gets or sets the base URL of the key or provider, or null for the public endpoint of the provider.</summary>
        public string? BaseUrl { get; set; }

        /// <summary>Gets or sets the model to use.</summary>
        public int? ModelId { get; set; }

        /// <summary>Gets or sets the model code to use.</summary>
        public string? ModelCode { get; set; }

        /// <summary>Gets or sets a value indicating whether a budget used its warning percent.</summary>
        public bool IsWarning { get; set; }

        /// <summary>
        /// Gets or sets how many models the account may use with the resolved key.
        /// </summary>
        public int AllowedModelCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the model the user asked for is one the account may use (true when none was asked for). When false the answer still carries the account's default model, and
        /// the service refuses the message.
        /// </summary>
        public bool RequestedModelAllowed { get; set; } = true;

        /// <summary>
        /// Gets or sets the display name of the resolved model.
        /// </summary>
        public string? ModelDisplayName { get; set; }

        /// <summary>
        /// Gets or sets the size of the resolved model: 1 Small, 2 Medium, 3 Large; null when not classified.
        /// </summary>
        public int? ModelSizeTier { get; set; }
    }

    /// <summary>
    /// A key read for use by the service (usp_ApiCredential_Manage ActionId 4): the only read that returns the cipher text. Never sent to a client.
    /// </summary>
    public class AIChatKeyUseResult
    {
        /// <summary>Gets or sets the key identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the account of a client key, or null for a platform key.</summary>
        public int? AccountId { get; set; }

        /// <summary>Gets or sets the provider.</summary>
        public int ProviderId { get; set; }

        /// <summary>Gets or sets the provider code.</summary>
        public string ProviderCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider kind.</summary>
        public int ProviderKind { get; set; }

        /// <summary>Gets or sets the source: 1 platform, 2 client.</summary>
        public int Source { get; set; }

        /// <summary>Gets or sets the label.</summary>
        public string? Label { get; set; }

        /// <summary>Gets or sets the name of the settings entry that holds a platform key.</summary>
        public string? KeyRef { get; set; }

        /// <summary>Gets or sets the cipher text of a client key.</summary>
        public byte[]? CipherText { get; set; }

        /// <summary>Gets or sets the master key identifier of a client key.</summary>
        public string? MasterKeyId { get; set; }

        /// <summary>Gets or sets the last four characters.</summary>
        public string? Last4 { get; set; }

        /// <summary>Gets or sets the base URL of the key or provider.</summary>
        public string? BaseUrl { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 Invalid, 3 Disabled.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets when the key was last validated.</summary>
        public DateTime? LastValidatedOn { get; set; }

        /// <summary>Gets or sets when the key expires.</summary>
        public DateTime? ExpiresOn { get; set; }
    }

    /// <summary>
    /// The model a connection test uses.
    /// </summary>
    public class AIKeyTestModelResult
    {
        /// <summary>Gets or sets the model identifier.</summary>
        public int ModelId { get; set; }

        /// <summary>Gets or sets the model code sent to the provider.</summary>
        public string ModelCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// A conversation header.
    /// </summary>
    public class AIChatConversationResult
    {
        /// <summary>Gets or sets the conversation identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the AI account.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the language, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string? Title { get; set; }

        /// <summary>Gets or sets when it started (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets when the last message was added (UTC).</summary>
        public DateTime LastMessageAt { get; set; }
    }

    /// <summary>
    /// The model calls a user and an account have made today (UTC), read by usp_Chat_Manage ActionId 6 for the per-day limits. A question answered from the FAQ is not a model call and is not counted.
    /// </summary>
    public class AIChatDailyCountResult
    {
        /// <summary>Gets or sets the model calls the user made since the start of the UTC day.</summary>
        public int UserCalls { get; set; }

        /// <summary>Gets or sets the model calls all users of the account made since the start of the UTC day.</summary>
        public int AccountCalls { get; set; }
    }

    /// <summary>
    /// The FAQ answers a user has received today (UTC), read by usp_Chat_Manage ActionId 7 for the per-day FAQ limit (AIChat:FaqAnswersPerUserPerDay).
    /// </summary>
    public class AIChatDailyFaqCountResult
    {
        /// <summary>Gets or sets the answers from the FAQ the user received since the start of the UTC day.</summary>
        public int UserFaqAnswers { get; set; }
    }

    /// <summary>
    /// One model the chat user can pick (AIAssistant.usp_Chat_Manage ActionId 8).
    /// </summary>
    public class AIChatModelResult
    {
        /// <summary>
        /// Gets or sets the model identifier to send as ModelId.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the display name of the model.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size: 1 Small, 2 Medium, 3 Large; null when not classified.
        /// </summary>
        public int? SizeTier { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this is the account's default model (the one used when the user picks none).
        /// </summary>
        public bool IsDefault { get; set; }

        /// <summary>
        /// Gets or sets the display name of the provider of the model: a customer can hold keys of several providers, so the picker labels or groups the models by it.
        /// </summary>
        public string ProviderName { get; set; } = string.Empty;
    }
    /// <summary>
    /// One message of a conversation.
    /// </summary>
    public class AIChatMessageResult
    {
        /// <summary>Gets or sets the message identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the role: 1 user, 2 assistant.</summary>
        public int Role { get; set; }

        /// <summary>Gets or sets the text.</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was written (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the stored text of the choice the assistant offered with this message (the ChoicesJson column), or null. Read by the service, which turns it into <see cref="Choices"/>; never sent to the page.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? ChoicesJson { get; set; }

        /// <summary>Gets or sets the choice the assistant offered with this message (a question and two to four options), or null. The page shows it under the message and lets the user choose only while no later message exists.</summary>
        public AIChoiceSetResult? Choices { get; set; }
    }

    /// <summary>
    /// A conversation with its latest messages, oldest first.
    /// </summary>
    public class AIChatConversationDetailResult: AIChatConversationResult
    {
        /// <summary>Gets or sets the latest messages, oldest first.</summary>
        public List<AIChatMessageResult> Messages { get; set; } = [];

        /// <summary>Gets or sets the approval cards of the conversation (pending and decided), oldest first; the page shows each after the assistant message it follows.</summary>
        public List<AIActionCardResult> Actions { get; set; } = [];
    }

    /// <summary>
    /// The identifier of a new row (usp_Chat_Manage ActionId 1 and 2).
    /// </summary>
    public class AIChatIdResult
    {
        /// <summary>Gets or sets the new identifier, or null when the conversation is not the user's.</summary>
        public long? Id { get; set; }
    }

    /// <summary>
    /// The page help of one page (usp_Knowledge_Manage ActionId 9).
    /// </summary>
    public class AIChatKnowledgeResult
    {
        /// <summary>Gets or sets the catalog version.</summary>
        public int VersionId { get; set; }

        /// <summary>Gets or sets the version number.</summary>
        public int VersionNumber { get; set; }

        /// <summary>Gets or sets the page code.</summary>
        public string PageCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the pack text of the page.</summary>
        public string PackText { get; set; } = string.Empty;

        /// <summary>Gets or sets the estimated tokens of the pack.</summary>
        public int PackTokenEstimate { get; set; }

        /// <summary>Gets or sets the content hash of the page: the SHA2-256 bytes of the stored <c>binary(32)</c> column, not text (a text property made Dapper fail to read the row).</summary>
        public byte[]? ContentHash { get; set; }
    }

    /// <summary>
    /// The rules pack (usp_Guardrail_Manage ActionId 7).
    /// </summary>
    public class AIChatRulesPackResult
    {
        /// <summary>Gets or sets the number of active rules.</summary>
        public int RuleCount { get; set; }

        /// <summary>Gets or sets the pack text.</summary>
        public string PackText { get; set; } = string.Empty;

        /// <summary>Gets or sets the estimated tokens.</summary>
        public int PackTokenEstimate { get; set; }

        /// <summary>Gets or sets the legend of the pack format.</summary>
        public string LegendText { get; set; } = string.Empty;

        /// <summary>Gets or sets the configuration version.</summary>
        public int ConfigVersion { get; set; }
    }

    /// <summary>
    /// A name found by a text query.
    /// </summary>
    public class AIChatNameResult
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// A route found by a text query.
    /// </summary>
    public class AIChatRouteResult
    {
        /// <summary>Gets or sets the route path.</summary>
        public string RoutePath { get; set; } = string.Empty;
    }

    /// <summary>
    /// The usage row written for one call (usp_Usage_Manage ActionId 1, first result set).
    /// </summary>
    public class AIChatUsageSavedResult
    {
        /// <summary>Gets or sets the new usage row.</summary>
        public long RequestId { get; set; }

        /// <summary>Gets or sets the weighted tokens debited.</summary>
        public long WeightedTokens { get; set; }

        /// <summary>Gets or sets the cost, or null when the model has no price.</summary>
        public decimal? Cost { get; set; }
    }

    /// <summary>
    /// What the portal chat client receives after one message.
    /// </summary>
    public class AIChatReplyResult
    {
        /// <summary>Gets or sets the conversation the message was added to (0 when the message was blocked before a conversation was used).</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the assistant text, or the English or Spanish block text when the limit is reached.</summary>
        public string Reply { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the organization's token limit blocked the message (the composer is disabled and nothing was sent to the provider).</summary>
        public bool IsBlocked { get; set; }

        /// <summary>Gets or sets a value indicating whether the safety rules replaced the user message or the assistant reply with a standard refusal.</summary>
        public bool IsRefused { get; set; }

        /// <summary>Gets or sets the warning text when the organization has used most of its tokens, otherwise empty.</summary>
        public string WarningText { get; set; } = string.Empty;

        /// <summary>Gets or sets the language of the texts, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the reply is a staff-approved FAQ answer that was given from the database with no model call and no model tokens; false for a model answer, a block and a refusal.</summary>
        public bool IsFromFaq { get; set; }

        /// <summary>
        /// Gets or sets the model that answered (AIAssistant.Model.Id); null for an answer that used no model (a FAQ answer, a blocked or refused message).
        /// </summary>
        public int? ModelId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the model that answered; null when no model answered.
        /// </summary>
        public string? ModelName { get; set; }

        /// <summary>
        /// Gets or sets the size of the model that answered: 1 Small, 2 Medium, 3 Large; null when it is not classified or no model answered.
        /// </summary>
        public int? ModelSizeTier { get; set; }

        /// <summary>
        /// Gets or sets the approval card of a change the assistant prepared for this message (nothing is saved until the user approves it); null for every other answer.
        /// </summary>
        public AIActionCardResult? PendingAction { get; set; }

        /// <summary>
        /// Gets or sets the choice the assistant offers instead of a plain question (a question and two to four options, one possibly recommended); null for every other answer. Choosing an option sends its label as the next message.
        /// </summary>
        public AIChoiceSetResult? Choices { get; set; }
    }

    /// <summary>
    /// The identifier of a new conversation.
    /// </summary>
    public class AIChatStartResult
    {
        /// <summary>Gets or sets the new conversation identifier.</summary>
        public long ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the model the next message will use when it names none, or the model asked for (AIAssistant.Model.Id).
        /// </summary>
        public int? ModelId { get; set; }

        /// <summary>
        /// Gets or sets the display name of the model named by ModelId.
        /// </summary>
        public string? ModelName { get; set; }

        /// <summary>
        /// Gets or sets the size of the model named by ModelId: 1 Small, 2 Medium, 3 Large; null when it is not classified or none was resolved.
        /// </summary>
        public int? ModelSizeTier { get; set; }
    }

    /// <summary>
    /// The outcome of a connection test, for the staff.
    /// </summary>
    public class AIKeyTestResult
    {
        /// <summary>Gets or sets the key tested.</summary>
        public int KeyId { get; set; }

        /// <summary>Gets or sets a value indicating whether the provider accepted the key.</summary>
        public bool IsValid { get; set; }

        /// <summary>Gets or sets the status the key has now: 1 Active, 2 Invalid, or the unchanged status when the test could not decide.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the reason code of a failure: None, AuthFailed, RateLimited, Unavailable, Timeout, BadRequest, NoAdapter, KeyUnavailable, UrlRefused or Other.</summary>
        public string ErrorKind { get; set; } = string.Empty;

        /// <summary>Gets or sets the model used for the test.</summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the input tokens of the test call.</summary>
        public long InputTokens { get; set; }

        /// <summary>Gets or sets the output tokens of the test call.</summary>
        public long OutputTokens { get; set; }
    }

    /// <summary>
    /// The outcome of the Send Test Message action, for the staff.
    /// </summary>
    public class AITestMessageResult
    {
        /// <summary>Gets or sets the reply text of the model.</summary>
        public string Reply { get; set; } = string.Empty;

        /// <summary>Gets or sets the model used.</summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the key source: 1 platform, 2 client.</summary>
        public int KeySource { get; set; }

        /// <summary>Gets or sets the input tokens.</summary>
        public long InputTokens { get; set; }

        /// <summary>Gets or sets the output tokens.</summary>
        public long OutputTokens { get; set; }

        /// <summary>Gets or sets the cache-read tokens.</summary>
        public long CacheReadTokens { get; set; }

        /// <summary>Gets or sets the cache-write tokens.</summary>
        public long CacheWriteTokens { get; set; }

        /// <summary>Gets or sets the weighted tokens debited from the budgets.</summary>
        public long WeightedTokens { get; set; }

        /// <summary>Gets or sets the usage row written for the call.</summary>
        public long RequestId { get; set; }

        /// <summary>Gets or sets the latency in milliseconds.</summary>
        public int LatencyMs { get; set; }
    }
}
