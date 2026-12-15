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

        /// <summary>Gets or sets a value indicating whether the user marked the conversation as a favorite.</summary>
        public bool IsFavorite { get; set; }

        /// <summary>Gets or sets the number of messages in the conversation (read with the list only; 0 elsewhere).</summary>
        public int MessageCount { get; set; }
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

        /// <summary>Gets or sets the rating the signed-in user gave to this answer: 1 helpful, 2 not helpful; null when none.</summary>
        public int? Rating { get; set; }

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

        /// <summary>Gets or sets the stored JSON of the cards the answer carried (the ExtrasJson column), or null. Read by the service, which turns it into <see cref="Visuals"/>, <see cref="Navigation"/> and <see cref="Form"/>; never sent to the page.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? ExtrasJson { get; set; }

        /// <summary>Gets or sets the figure cards and charts the answer carried (built by the server from the data it read), so a reopened conversation shows them again; empty when none.</summary>
        public List<AIVisualCardResult> Visuals { get; set; } = [];

        /// <summary>Gets or sets the navigation card the answer carried (menu path and buttons), or null.</summary>
        public AINavigationCardResult? Navigation { get; set; }

        /// <summary>Gets or sets the in-chat form the answer opened, or null. The page shows it again under the last message while no later message exists.</summary>
        public AIActionFormResult? Form { get; set; }

        /// <summary>Gets or sets the suggested follow-up questions the answer carried (at most three, in the language of the chat, written by the server from what ran), so a reopened conversation shows them again; empty when none. The page shows them as chips under the last message and sends the chosen text as the next message.</summary>
        public List<string> FollowUps { get; set; } = [];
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
    /// The outcome of a change of the user's own chat data (usp_Chat_Manage ActionId 9, 10 and 11): how many rows it reached.
    /// </summary>
    public class AIChatAffectedResult
    {
        /// <summary>Gets or sets the number of rows the change reached: 1, or 0 when the conversation or the answer is not the user's.</summary>
        public int Affected { get; set; }

        /// <summary>Gets or sets the rating the user had before this change (usp_Chat_Manage ActionId 11 only): 0 none, 1 up, 2 down. Other actions leave it 0.</summary>
        public int PreviousRating { get; set; }
    }

    /// <summary>
    /// The question behind a rated answer (usp_Chat_Manage ActionId 13): the user message that came before the answer and what the answer was recorded with. The question text is used once, to build the
    /// question key the statistics are counted under, and is never stored or logged by the feedback path.
    /// </summary>
    public class AIChatRatedQuestionResult
    {
        /// <summary>Gets or sets the rated assistant message.</summary>
        public long MessageId { get; set; }

        /// <summary>Gets or sets the language of the conversation.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the text of the user message that came before the answer.</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the page the question was asked on, or null.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the FAQ entry the answer came from, or null for a model answer.</summary>
        public int? FaqEntryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the question of this answer was counted in the question statistics.</summary>
        public bool QuestionTracked { get; set; }

        /// <summary>Gets or sets a value indicating whether the question was the first message of its conversation (the chat counts only the first turn).</summary>
        public bool IsFirstTurn { get; set; }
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
    /// One row of the pages a navigation card is built from: a page of the Published catalog, one of its parents or one of its add pages.
    /// </summary>
    public class AIChatNavigationRowResult
    {
        /// <summary>Gets or sets the page (found by its route in the reply) the row belongs to.</summary>
        public int RootId { get; set; }

        /// <summary>Gets or sets the place of the row: 0 the page itself, 1 and more its parents (nearest first), -1 an add page under it.</summary>
        public int Depth { get; set; }

        /// <summary>Gets or sets the page id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind: 0 a module (a menu group with no route), 1 a page.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the route of the page; null for a module.</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the English title.</summary>
        public string TitleEn { get; set; } = string.Empty;

        /// <summary>Gets or sets the Spanish title.</summary>
        public string TitleEs { get; set; } = string.Empty;

        /// <summary>Gets or sets the menu feature of the portal the page is listed under (its Read right opens it); null for a page the menu does not list.</summary>
        public int? SourceFeatureId { get; set; }
    }

    /// <summary>
    /// One Published page the page finder ranks: its route, its titles in both languages, its parent's titles and its purpose text.
    /// </summary>
    public class AIChatFinderPageResult
    {
        /// <summary>Gets or sets the route of the page.</summary>
        public string RoutePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the English title.</summary>
        public string TitleEn { get; set; } = string.Empty;

        /// <summary>Gets or sets the Spanish title.</summary>
        public string TitleEs { get; set; } = string.Empty;

        /// <summary>Gets or sets the English title of the parent (a menu group or a page); null for a page with no parent.</summary>
        public string? ParentTitleEn { get; set; }

        /// <summary>Gets or sets the Spanish title of the parent; null for a page with no parent.</summary>
        public string? ParentTitleEs { get; set; }

        /// <summary>Gets or sets the English purpose text, which says when the page is not available in the portal yet; may be null.</summary>
        public string? PurposeEn { get; set; }
    }

    /// <summary>
    /// The navigation card of a reply: the pages of the portal menu the reply names and the signed-in user's role may open, with the menu path and the buttons. Built from the Published knowledge catalog, never by the model.
    /// </summary>
    public class AINavigationCardResult
    {
        /// <summary>Gets or sets the pages, in the order the reply names them (at most three).</summary>
        public List<AINavigationPageResult> Pages { get; set; } = [];
    }

    /// <summary>
    /// One page of a navigation card.
    /// </summary>
    public class AINavigationPageResult
    {
        /// <summary>Gets or sets the page title in the language of the chat.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the menu path, from the menu group to the page, each title in the language of the chat.</summary>
        public List<string> Path { get; set; } = [];

        /// <summary>Gets or sets the route of the page inside the portal app (opens with no model call).</summary>
        public string Route { get; set; } = string.Empty;

        /// <summary>Gets or sets the actions on the page the role may use and that open with a route (the add pages), at most two.</summary>
        public List<AINavigationLinkResult> Links { get; set; } = [];

        /// <summary>Gets or sets the values the chat read from a table the user pasted, to fill the form this page opens (an add page only); null for every other page.</summary>
        public AINavigationPrefillResult? Prefill { get; set; }
    }

    /// <summary>
    /// The values of one pasted record for an add form, and the fields that are still empty. The portal fills the form from them when the person opens the page from the card; nothing is saved by the chat.
    /// </summary>
    public class AINavigationPrefillResult
    {
        /// <summary>Gets or sets the record name shown on the card (for example the parish name).</summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>Gets or sets the values by form field name (name, patron, addressLine1 ...), as text; a date is yyyy-MM-dd. A password is never in it.</summary>
        public Dictionary<string, string> Values { get; set; } = [];

        /// <summary>Gets or sets the labels (in the chat language) of the required fields the table did not fill, so the person knows what to complete.</summary>
        public List<string> Missing { get; set; } = [];
    }

    /// <summary>
    /// One button of a navigation card page that opens another page.
    /// </summary>
    public class AINavigationLinkResult
    {
        /// <summary>Gets or sets the button label (the title of the page it opens).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page inside the portal app.</summary>
        public string Route { get; set; } = string.Empty;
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
        /// <summary>Gets or sets the identifier of the stored answer, so the person can rate it at once (thumbs up or down); null when the answer was not stored (a refusal, a blocked message).</summary>
        public long? MessageId { get; set; }

        /// <summary>Gets or sets the conversation the message was added to (0 when the message was blocked before a conversation was used).</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the assistant text, or the English or Spanish block text when the limit is reached.</summary>
        public string Reply { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the organization's token limit blocked the message (the composer is disabled and nothing was sent to the provider).</summary>
        public bool IsBlocked { get; set; }

        /// <summary>Gets or sets a value indicating whether the safety rules replaced the user message or the assistant reply with a standard refusal.</summary>
        public bool IsRefused { get; set; }

        /// <summary>Gets or sets a value indicating whether the reply is the access notice: the user asked to add or change something on a page where their role has no Read/Write right, so nothing was started and the reply says whom to ask for access. The page shows it as a warning.</summary>
        public bool IsAccessDenied { get; set; }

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

        /// <summary>
        /// Gets or sets the in-chat form the page shows under the reply (a box for each field, then the approval card): set when the user asked to add something that has a form, or when the assistant needs values only a form collects; null for every other answer. Not stored: a reopened conversation does not show it (the Forms menu still opens it).
        /// </summary>
        public AIActionFormResult? Form { get; set; }

        /// <summary>
        /// Gets or sets the navigation card: the pages of the portal menu this reply names that the user's role may open, with the menu path and buttons to open them (no model call); null when the reply names none. Not stored: a reopened conversation does not show it.
        /// </summary>
        public AINavigationCardResult? Navigation { get; set; }

        /// <summary>
        /// Gets or sets the figure cards and charts built from the data a tool read for this reply (counts the server read itself, never numbers the model wrote); empty for every other answer. Not stored: a reopened conversation does not show them.
        /// </summary>
        public List<AIVisualCardResult> Visuals { get; set; } = [];

        /// <summary>
        /// Gets or sets the suggested follow-up questions (at most three, in the language of the chat): written by the server from what ran (the data tools, never the model) and only for tools the role may read; empty for every other answer. Choosing one sends its text as the next message. Stored with the message, so a reopened conversation shows them again.
        /// </summary>
        public List<string> FollowUps { get; set; } = [];
    }

    /// <summary>
    /// One figure of a visual card (a KPI): a label, a whole number and an optional note such as the period.
    /// </summary>
    public class AIVisualKpiResult
    {
        /// <summary>Gets or sets the label (Title Case, in the language of the chat).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the figure.</summary>
        public int Value { get; set; }

        /// <summary>Gets or sets a short note under the figure (for example the period), or empty.</summary>
        public string Hint { get; set; } = string.Empty;
    }

    /// <summary>
    /// One bar of a visual chart.
    /// </summary>
    public class AIVisualBarResult
    {
        /// <summary>Gets or sets the label of the bar (Title Case, in the language of the chat).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the value of the bar.</summary>
        public int Value { get; set; }
    }

    /// <summary>
    /// A bar chart of figures that share one scale (people with people, groups with groups), largest first.
    /// </summary>
    public class AIVisualChartResult
    {
        /// <summary>Gets or sets the title of the chart (Title Case).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the bars, largest first.</summary>
        public List<AIVisualBarResult> Bars { get; set; } = [];
    }

    /// <summary>
    /// The figures a data answer shows as cards and charts: built by the server from the rows of a tool run, so every number is the portal's own and is within the user's rights.
    /// </summary>
    public class AIVisualCardResult
    {
        /// <summary>Gets or sets the title of the card (Title Case).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the headline figures.</summary>
        public List<AIVisualKpiResult> Kpis { get; set; } = [];

        /// <summary>Gets or sets the charts, none when no figures share a scale.</summary>
        public List<AIVisualChartResult> Charts { get; set; } = [];

        /// <summary>Gets or sets where the figures come from (for example "Diocese Dashboard", "Birthdays", "Events"), in the language of the chat; built from the tool that ran, never from the model; null when not known.</summary>
        public string? Source { get; set; }

        /// <summary>Gets or sets at most three short observations about the figures (the largest, the ones with no records), written by the server from the numbers alone with no cause or assumption, in the language of the chat; empty when the card shows fewer than three figures.</summary>
        public List<string> Observations { get; set; } = [];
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
