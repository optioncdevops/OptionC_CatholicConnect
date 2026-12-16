namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIChat
{
    /// <summary>
    /// The column lengths and fixed values of the portal chat: the validators refuse a longer value and the repository sizes its parameters with them.
    /// </summary>
    public static class AIChatLimits
    {
        /// <summary>The longest message a user may send.</summary>
        public const int MessageMaxLength = 4000;

        /// <summary>The longest staff test message.</summary>
        public const int TestMessageMaxLength = 500;

        /// <summary>The longest page route the browser may name (the column of AIAssistant.KnowledgePage.RoutePath).</summary>
        public const int RoutePathMaxLength = 200;

        /// <summary>The longest conversation title (the column of AIAssistant.Conversation.Title).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>The longest reason a user may type with a thumbs down (the column of AIAssistant.MessageFeedback.Comment).</summary>
        public const int FeedbackCommentMaxLength = 300;

        /// <summary>The longest language text of a conversation (the column of AIAssistant.Conversation.Language).</summary>
        public const int LanguageMaxLength = 10;

        /// <summary>The longest portal code of the knowledge catalog.</summary>
        public const int PortalCodeMaxLength = 20;

        /// <summary>The most pages the page finder reads for one portal (a portal has about 250 Published pages).</summary>
        public const int FinderMaxPages = 500;

        /// <summary>The longest comma list of routes sent to the navigation read (at most three routes of at most 200 characters each, with the commas).</summary>
        public const int NavigationRoutesMaxLength = 700;

        /// <summary>The longest error or rule code stored with a usage row (the column of AIAssistant.AssistantRequest.ErrorCode).</summary>
        public const int ErrorCodeMaxLength = 50;

        /// <summary>The role value of a message written by the user.</summary>
        public const int UserRole = 1;

        /// <summary>The role value of a message written by the assistant.</summary>
        public const int AssistantRole = 2;

        /// <summary>The outcome value of a usage row for a call that was answered.</summary>
        public const int OutcomeOk = 1;

        /// <summary>The outcome value of a usage row for a call that failed.</summary>
        public const int OutcomeError = 2;

        /// <summary>The error code stored with a usage row when the provider answered but the answer could not be screened or stored (the call was paid for, the user got a safe failure).</summary>
        public const string ScreeningFailedCode = "SCREENING_FAILED";

        /// <summary>The scope name written to the log when a user reached the per-day limit of model calls.</summary>
        public const string DailyScopeUser = "user";

        /// <summary>The scope name written to the log when an account reached the per-day limit of model calls.</summary>
        public const string DailyScopeAccount = "account";

        /// <summary>The portal code of the Diocese portal in the knowledge catalog.</summary>
        public const string DiocesePortal = Constant.PortalName.Diocese;

        /// <summary>The portal code of the Parish portal in the knowledge catalog.</summary>
        public const string ParishPortal = Constant.PortalName.Parish;

        /// <summary>The sort column the conversation list accepts (the list is always newest first).</summary>
        public static readonly IReadOnlyCollection<string> ConversationSortColumns = ["LastMessageAt"];
    }

    /// <summary>
    /// Input DTO of the conversation reads: one conversation of the signed-in user.
    /// </summary>
    public class AIChatConversationKeyDTO
    {
        /// <summary>
        /// Gets or sets the conversation identifier.
        /// </summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// Query DTO of the conversation list of the signed-in user: the paging columns and an optional search (a part of the conversation title); the list is always the newest conversation first.
    /// </summary>
    public class AIChatConversationQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether only the favorite conversations are listed.
        /// </summary>
        public bool FavoritesOnly { get; set; }
    }

    /// <summary>
    /// Input DTO to mark one conversation of the signed-in user as a favorite or to take the mark away. The user is never part of it: it comes from the verified token.
    /// </summary>
    public class AIChatFavoriteDTO
    {
        /// <summary>
        /// Gets or sets the conversation identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the conversation is a favorite.
        /// </summary>
        public bool IsFavorite { get; set; }
    }

    /// <summary>
    /// Input DTO to rename one conversation of the signed-in user. The user is never part of it: it comes from the verified token.
    /// </summary>
    public class AIChatRenameDTO
    {
        /// <summary>
        /// Gets or sets the conversation identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the new title (plain text, at most <see cref="AIChatLimits.TitleMaxLength"/> characters).
        /// </summary>
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the thumbs a user gives to one answer of the assistant. The user is never part of it: it comes from the verified token.
    /// </summary>
    public class AIChatFeedbackDTO
    {
        /// <summary>
        /// Gets or sets the answer (the assistant message) that is rated.
        /// </summary>
        public long MessageId { get; set; }

        /// <summary>
        /// Gets or sets the rating: 1 helpful, 2 not helpful, 0 removes the rating.
        /// </summary>
        public int Rating { get; set; }

        /// <summary>
        /// Gets or sets the optional reason typed with a thumbs down (plain text, at most <see cref="AIChatLimits.FeedbackCommentMaxLength"/> characters); ignored for any other rating.
        /// </summary>
        public string? Comment { get; set; }
    }

    /// <summary>
    /// Input DTO to send one chat message. The diocese, parish and user are never part of it: they come from the verified token.
    /// </summary>
    public class AIChatMessageDTO
    {
        /// <summary>
        /// Gets or sets the conversation the message belongs to; null or 0 starts a new conversation.
        /// </summary>
        public long? ConversationId { get; set; }

        /// <summary>
        /// Gets or sets the text the user typed (required, at most 4000 characters).
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the route of the page the user is looking at, for example /families; it only selects the page help the assistant is given, it grants nothing.
        /// </summary>
        public string RoutePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the model the user picked (an id from GetAIChatModelList), or null for the account's default model. A model the account may not use is refused; nothing is sent to a provider.
        /// </summary>
        public int? ModelId { get; set; }
    }

    /// <summary>
    /// Optional input DTO to start a conversation. Bound from the JSON body of AIChatController.StartAIChatConversation; the body may be left out. The conversation keeps no model (the model is chosen
    /// per message), so a model given here is only checked and echoed back.
    /// </summary>
    public class AIChatStartConversationDTO
    {
        /// <summary>
        /// Gets or sets the model the user wants to use, or null for the account's default model.
        /// </summary>
        public int? ModelId { get; set; }
    }
    /// <summary>
    /// Repository input to start a conversation.
    /// </summary>
    public class AIChatStartDTO
    {
        /// <summary>Gets or sets the AI account the conversation is in.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the signed-in user, from the token.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the language of the conversation, en or es.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Gets or sets the title, taken from the first message and cut to the column length.</summary>
        public string? Title { get; set; }
    }

    /// <summary>
    /// Repository input to read the messages of a conversation or add one to it.
    /// </summary>
    public class AIChatMessageStoreDTO
    {
        /// <summary>
        /// Gets or sets the account the conversation must belong to: the account the access check returned for the token, never a request value; a conversation of another account is not found.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the conversation; the procedure checks that it belongs to the user.</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the signed-in user, from the token.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the role, 1 user or 2 assistant (ignored when reading).</summary>
        public int Role { get; set; }

        /// <summary>Gets or sets the message text (ignored when reading).</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of messages to read, newest last (ignored when adding).</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets the JSON text of the choice the assistant offered with this message, or null (an assistant message only; ignored when reading).</summary>
        public string? ChoicesJson { get; set; }

        /// <summary>Gets or sets the JSON text of the cards the answer carries (figure cards, navigation card, form), or null (an assistant message only; ignored when reading).</summary>
        public string? ExtrasJson { get; set; }

        /// <summary>Gets or sets the page the question was asked on, or null (an assistant message only; kept so a later rating of the answer reaches the question statistics of that page).</summary>
        public string? RoutePath { get; set; }

        /// <summary>Gets or sets the FAQ entry the answer came from, or null for a model answer (an assistant message only).</summary>
        public int? FaqEntryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the question of this answer was counted in the question statistics, so a rating of the answer may reach them (an assistant message only).</summary>
        public bool QuestionTracked { get; set; }
    }

    /// <summary>
    /// Repository input to read the Published page help of one page.
    /// </summary>
    public class AIChatKnowledgeDTO
    {
        /// <summary>Gets or sets the portal code of the catalog, diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the page.</summary>
        public string RoutePath { get; set; } = string.Empty;
    }

    /// <summary>
    /// Repository input to read the pages a navigation card is built for.
    /// </summary>
    public class AIChatNavigationDTO
    {
        /// <summary>Gets or sets the portal code of the token, diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the comma list of routes (lower case, as the Published catalog holds them) found in the reply.</summary>
        public string Routes { get; set; } = string.Empty;
    }

    /// <summary>
    /// Repository input to read the pages the page finder ranks.
    /// </summary>
    public class AIChatFinderDTO
    {
        /// <summary>Gets or sets the portal code of the token, diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// Repository input to find the names of other organizations in an assistant reply.
    /// </summary>
    public class AIChatForeignNamesDTO
    {
        /// <summary>Gets or sets the diocese of the signed-in user, from the token.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the parish of the signed-in user, from the token; 0 for a diocese-level user.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the reply text to search.</summary>
        public string ReplyText { get; set; } = string.Empty;
    }

    /// <summary>
    /// Repository input to record one model call (usp_Usage_Manage ActionId 1); the weighted tokens and the cost are computed in SQL.
    /// </summary>
    public class AIChatUsageDTO
    {
        /// <summary>Gets or sets the conversation, or null for a test message.</summary>
        public long? ConversationId { get; set; }

        /// <summary>Gets or sets the AI account the call is charged to.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the user of the call: the portal user, or 0 for a staff test message.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the diocese whose budgets are debited.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the parish whose budget is debited, or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the key that served the call.</summary>
        public int CredentialId { get; set; }

        /// <summary>Gets or sets the key source: 1 platform, 2 client.</summary>
        public int KeySource { get; set; }

        /// <summary>Gets or sets the provider.</summary>
        public int ProviderId { get; set; }

        /// <summary>Gets or sets the model.</summary>
        public int ModelId { get; set; }

        /// <summary>Gets or sets the input tokens.</summary>
        public long InputTokens { get; set; }

        /// <summary>Gets or sets the output tokens.</summary>
        public long OutputTokens { get; set; }

        /// <summary>Gets or sets the cache-read tokens.</summary>
        public long CacheReadTokens { get; set; }

        /// <summary>Gets or sets the cache-write tokens.</summary>
        public long CacheWriteTokens { get; set; }

        /// <summary>Gets or sets the latency in milliseconds.</summary>
        public int LatencyMs { get; set; }

        /// <summary>Gets or sets the outcome: 1 OK, 2 Error.</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the short error or rule code, or null.</summary>
        public string? ErrorCode { get; set; }
    }

    /// <summary>
    /// Repository input to set the status of a key after a connection test or a provider refusal.
    /// </summary>
    public class AIKeyTestStatusDTO
    {
        /// <summary>Gets or sets the key.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the new status: 1 Active, 2 Invalid.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the staff user who ran the test, or null when the system did (a provider refusal in the chat).</summary>
        public int? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Input DTO of the connection test of one key (TestAIKey).
    /// </summary>
    public class AIKeyTestDTO
    {
        /// <summary>
        /// Gets or sets the key to test (AIAssistant.ApiCredential.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the Send Test Message action of one AI customer.
    /// </summary>
    public class AICustomerTestMessageDTO
    {
        /// <summary>
        /// Gets or sets the AI customer (AIAssistant.TenantAiAccount.Id) whose key, model and budgets are used.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the short message to send; empty means the default greeting text.
        /// </summary>
        public string? Message { get; set; }
    }
}
