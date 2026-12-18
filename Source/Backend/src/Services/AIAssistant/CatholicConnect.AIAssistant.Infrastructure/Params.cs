namespace CatholicConnect.AIAssistant.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the AIAssistant microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (AICustomer for AICustomerController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.AICustomer.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.AICustomer.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the AIAssistant microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO), the user identifier and the parish filter that two procedures take.
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The comma separated ids of the models: the models allowed for a customer (NULL leaves them as they are, empty means all) or the models a key was bought for (NULL or empty means every model of the provider).</summary>
            public const string ModelIds = "@ModelIds";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The outcome of a model call: 1 OK, 2 Error, 3 Blocked (the usage filter and the usage record).</summary>
            public const string Outcome = "@Outcome";

            /// <summary>A user: the staff user whose right is checked, the user allowed or stopped on an AI Customer, or the signed-in staff user who creates, edits, publishes or discards a knowledge version or adds or changes a guardrail rule (always from UserContextData).</summary>
            public const string UserId = "@UserId";

            /// <summary>A parish: the parish of a parish account, the parish a user list is limited to, or the parish of the signed-in portal user.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>A diocese: the diocese of a diocese account (also a list filter), or the diocese of the signed-in portal user.</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The AI Customer account whose users or key are managed.</summary>
            public const string AccountId = "@AccountId";

            /// <summary>The signed-in staff user who adds the row (an account, a key, a model or a key).</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>The signed-in staff user who changes the row (an account, a key status, a provider, a model, a token weight or a budget).</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>The conversation of a chat message, a usage row or a FAQ answer record (the chat and the FAQ procedures both take it).</summary>
            public const string ConversationId = "@ConversationId";

            /// <summary>The latency of one call or one FAQ answer in milliseconds (the usage record of a model call and of a FAQ answer).</summary>
            public const string LatencyMs = "@LatencyMs";

            /// <summary>The identifier of the row a procedure reads or changes (an account, a key, a provider or a model).</summary>
            public const string Id = "@Id";

            /// <summary>The provider of a key or a model (also the filter of the model list).</summary>
            public const string ProviderId = "@ProviderId";

            /// <summary>The model of a usage filter or a token weight.</summary>
            public const string ModelId = "@ModelId";

            /// <summary>The key (AIAssistant.ApiCredential.Id): the credential that served a model call (the usage record), or the platform key linked to or unlinked from an AI customer. The chat and the AI Customers procedures both take it.</summary>
            public const string CredentialId = "@CredentialId";

            /// <summary>The active flag of a provider, a model, a budget or a guardrail rule.</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The portal code of the knowledge catalog (diocese, parish, ...): the chat reads the page of a portal and the staff screens list, create and publish its versions.</summary>
            public const string PortalCode = "@PortalCode";

            /// <summary>The portal a guardrail rule applies to (NULL = every portal): the chat reads the rules pack of its portal and the staff screens add, edit and list the rules.</summary>
            public const string PortalScope = "@PortalScope";

            /// <summary>The language of a conversation, of a FAQ entry or of an asked question: en or es (the chat, the FAQ and the question statistics).</summary>
            public const string Language = "@Language";

            /// <summary>The route of a page: the page the chat user is on, the page a FAQ entry or an asked question belongs to (the chat, the FAQ and the question statistics).</summary>
            public const string RoutePath = "@RoutePath";

            /// <summary>The SHA-256 of a normalized question as 64 hex characters, made by the service (a FAQ entry and the question statistics).</summary>
            public const string QuestionKeyHex = "@QuestionKeyHex";
        }

        /// <summary>
        /// Parameters of the AICustomerController procedure (AIAssistant.usp_TenantAccount_Manage) that no other controller uses.
        /// </summary>
        public static class AICustomer
        {
            /// <summary>1 diocese account, 2 parish account (also a list filter).</summary>
            public const string TenantType = "@TenantType";

            /// <summary>The switch of the account (also a list filter).</summary>
            public const string IsEnabled = "@IsEnabled";

            /// <summary>The default language: en, es or auto.</summary>
            public const string DefaultLanguage = "@DefaultLanguage";

            /// <summary>The name the assistant shows.</summary>
            public const string AssistantName = "@AssistantName";

            /// <summary>The greeting text.</summary>
            public const string Greeting = "@Greeting";

            /// <summary>The tone of the answers.</summary>
            public const string Tone = "@Tone";

            /// <summary>The "contact OptionC" text in English.</summary>
            public const string SupportContactTextEn = "@SupportContactTextEn";

            /// <summary>The "contact OptionC" text in Spanish.</summary>
            public const string SupportContactTextEs = "@SupportContactTextEs";

            /// <summary>Whether every user of the scope may use the assistant.</summary>
            public const string AllowAllUsers = "@AllowAllUsers";

            /// <summary>The data policy version the customer accepted.</summary>
            public const string DataPolicyVersion = "@DataPolicyVersion";

            /// <summary>The provider named in the consent.</summary>
            public const string ConsentProviderId = "@ConsentProviderId";

            /// <summary>Who accepted the data policy.</summary>
            public const string AcceptedByName = "@AcceptedByName";

            /// <summary>The date it was accepted.</summary>
            public const string AcceptedOn = "@AcceptedOn";

            /// <summary>The reference of the written consent.</summary>
            public const string ConsentReference = "@ConsentReference";

            /// <summary>Parameter: the default model of the customer.</summary>
            public const string DefaultModelId = "@DefaultModelId";

            /// <summary>The comma separated ids of the providers whose active models the picker lists (empty or null: the providers of the account's usable keys, else every provider).</summary>
            public const string ProviderIds = "@ProviderIds";

            /// <summary>The list filter by status: 1 Active, 2 Warning, 3 Blocked, 4 Disabled.</summary>
            public const string StatusFilter = "@StatusFilter";
        }

        /// <summary>
        /// Parameters of the AICustomerUserController procedure (AIAssistant.usp_TenantUser_Manage) that no other controller uses.
        /// </summary>
        public static class AICustomerUser
        {
            /// <summary>1 allow the user, 0 stop the user.</summary>
            public const string IsAllowed = "@IsAllowed";

            /// <summary>The language the user chats in: en, es or NULL.</summary>
            public const string Language = "@Language";

            /// <summary>The comma separated ids of the users the allowed set is replaced with.</summary>
            public const string UserIds = "@UserIds";

            /// <summary>The list filter: only the allowed users.</summary>
            public const string OnlyAllowed = "@OnlyAllowed";

            /// <summary>The signed-in user who allows a user.</summary>
            public const string GrantedBy = "@GrantedBy";

            /// <summary>The signed-in user who stops a user.</summary>
            public const string RevokedBy = "@RevokedBy";
        }

        /// <summary>
        /// Parameters of the AICustomerKeyController procedures (AIAssistant.usp_CustomerKey_Add and usp_ApiCredential_Manage) that no other controller uses.
        /// </summary>
        public static class AICustomerKey
        {
            /// <summary>The key source filter of the key list: 1 platform key, 2 client key.</summary>
            public const string Source = "@Source";

            /// <summary>The status of a key (the list filter and the new status): 1 Active, 2 Invalid, 3 Disabled.</summary>
            public const string Status = "@Status";

            /// <summary>1 when the status comes from a connection test (it stamps the validation time), 0 when staff changed it by hand.</summary>
            public const string IsTest = "@IsTest";

            /// <summary>The label of the key.</summary>
            public const string Label = "@Label";

            /// <summary>The key as AES-GCM cipher text (nonce, tag and data); the plain key never reaches SQL Server.</summary>
            public const string CipherText = "@CipherText";

            /// <summary>Which master key encrypted the key, for a later rotation.</summary>
            public const string MasterKeyId = "@MasterKeyId";

            /// <summary>The last four characters of the key, for recognition.</summary>
            public const string Last4 = "@Last4";

            /// <summary>The token limit of the key in tokens; NULL means no limit.</summary>
            public const string TokenLimit = "@TokenLimit";

            /// <summary>How the limit counts: 1 Total (one time), 2 Monthly.</summary>
            public const string LimitPeriod = "@LimitPeriod";

            /// <summary>A comma list of model codes of the provider; the procedure creates each one that does not exist yet as an active model (display name = the code) and reuses the others.</summary>
            public const string NewModelCodes = "@NewModelCodes";
        }

        /// <summary>
        /// Parameters of the staff right check (AIAssistant.usp_StaffAccess_Check) that no controller uses.
        /// </summary>
        public static class StaffAccess
        {
            /// <summary>The menu feature (ParishAcutis.ModuleFeature.Id) whose right is read.</summary>
            public const string FeatureId = "@FeatureId";
        }

        /// <summary>
        /// Parameters of the AIUsageController procedure (AIAssistant.usp_Usage_Manage) that no other controller uses.
        /// </summary>
        public static class AIUsage
        {
            /// <summary>The first day of the range (inclusive).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The end of the range (exclusive).</summary>
            public const string DateTo = "@DateTo";
        }

        /// <summary>
        /// Parameters of the portal chat (usp_Chat_Manage, usp_Usage_Manage ActionId 1, usp_Knowledge_Manage ActionId 9, usp_Guardrail_Manage ActionId 7, the key reads and the chat queries)
        /// that no other controller uses.
        /// </summary>
        public static class AIChat
        {
            /// <summary>The title of a conversation.</summary>
            public const string Title = "@Title";

            /// <summary>The thumbs a user gave to an answer: 1 helpful, 2 not helpful, 0 none.</summary>
            public const string Rating = "@Rating";

            /// <summary>The assistant message that is rated.</summary>
            public const string MessageId = "@MessageId";

            /// <summary>Whether a conversation is a favorite (set) or only the favorites are listed (filter).</summary>
            public const string IsFavorite = "@IsFavorite";

            /// <summary>Lists only the favorite conversations.</summary>
            public const string FavoritesOnly = "@FavoritesOnly";

            /// <summary>The role of a message: 1 user, 2 assistant.</summary>
            public const string Role = "@Role";

            /// <summary>The text of a message.</summary>
            public const string Content = "@Content";

            /// <summary>The JSON text of the choice the assistant offered with a message.</summary>
            public const string ChoicesJson = "@ChoicesJson";

            /// <summary>The JSON text of the cards an answer carries (figure cards, navigation card, form).</summary>
            public const string ExtrasJson = "@ExtrasJson";

            /// <summary>The comma list of routes whose pages the navigation card is built for.</summary>
            public const string Routes = "@Routes";

            /// <summary>The most rows a bounded text query returns (a TOP).</summary>
            public const string MaxRows = "@MaxRows";

            /// <summary>The text of an assistant reply that is checked for the names of other organizations.</summary>
            public const string ReplyText = "@ReplyText";

            /// <summary>The key source snapshot: 1 platform, 2 client.</summary>
            public const string KeySource = "@KeySource";

            /// <summary>The input tokens of one call.</summary>
            public const string InputTokens = "@InputTokens";

            /// <summary>The output tokens of one call.</summary>
            public const string OutputTokens = "@OutputTokens";

            /// <summary>The cache-read tokens of one call.</summary>
            public const string CacheReadTokens = "@CacheReadTokens";

            /// <summary>The cache-write tokens of one call.</summary>
            public const string CacheWriteTokens = "@CacheWriteTokens";

            /// <summary>The short error or rule code of one call.</summary>
            public const string ErrorCode = "@ErrorCode";

            /// <summary>Parameter: the model the chat user asked for.</summary>
            public const string RequestedModelId = "@RequestedModelId";

            /// <summary>Parameter: the FAQ entry an assistant message was answered from.</summary>
            public const string FaqEntryId = "@FaqEntryId";

            /// <summary>Parameter: 1 when the question of the answer was counted in the question statistics.</summary>
            public const string QuestionTracked = "@QuestionTracked";
        }

        /// <summary>
        /// Parameters of the AIKnowledgeController procedure (AIAssistant.usp_Knowledge_Manage) that no other controller uses. The portal code is Common.
        /// </summary>
        public static class AIKnowledge
        {
            /// <summary>The knowledge version (a Draft under review, the Published one or an archived one) an action reads or changes (also the version filter of the version and glossary lists).</summary>
            public const string VersionId = "@VersionId";

            /// <summary>The label of the build a Draft is created for.</summary>
            public const string BuildLabel = "@BuildLabel";

            /// <summary>The JSON array of glossary terms of ActionId 5 (one term from the staff screen).</summary>
            public const string Json = "@Json";

            /// <summary>1 when the JSON replaces the whole set; the staff screen always sends 0 (one term is added or changed).</summary>
            public const string ReplaceAll = "@ReplaceAll";

            /// <summary>The code of a page inside a version.</summary>
            public const string PageCode = "@PageCode";

            /// <summary>The list filter: the pages under one parent page.</summary>
            public const string ParentId = "@ParentId";

            /// <summary>The list filter by version status: 1 Draft, 2 Published, 3 Archived, 4 Discarded.</summary>
            public const string Status = "@Status";

            /// <summary>The Spanish title of a page.</summary>
            public const string TitleEs = "@TitleEs";

            /// <summary>The English purpose text of a page.</summary>
            public const string PurposeEn = "@PurposeEn";

            /// <summary>The Spanish purpose text of a page.</summary>
            public const string PurposeEs = "@PurposeEs";

            /// <summary>The code of a field of a page.</summary>
            public const string FieldCode = "@FieldCode";

            /// <summary>The sensitivity of a field: 0 none, 1 personal, 2 sensitive, 3 restricted.</summary>
            public const string Sensitivity = "@Sensitivity";

            /// <summary>The freshness list filter by kind of finding: 1 uncovered, 2 orphaned, 3 thin.</summary>
            public const string Kind = "@Kind";
        }

        /// <summary>
        /// Parameters of the AIRuleController procedure (AIAssistant.usp_Guardrail_Manage) that no other controller uses. The portal scope is Common.
        /// </summary>
        public static class AIRule
        {
            /// <summary>The code of a rule: capital letters, digits and the underscore.</summary>
            public const string Code = "@Code";

            /// <summary>The category of a rule (also a list filter).</summary>
            public const string Category = "@Category";

            /// <summary>The effect of a rule (also a list filter).</summary>
            public const string Effect = "@Effect";

            /// <summary>What a rule is about (also a list filter).</summary>
            public const string Subject = "@Subject";

            /// <summary>The catalog verb a rule applies to, or NULL for any.</summary>
            public const string AppliesToVerb = "@AppliesToVerb";

            /// <summary>Whether a rule applies to any verb that changes data.</summary>
            public const string AppliesToChange = "@AppliesToChange";

            /// <summary>Whether a rule applies only to a destructive catalog action.</summary>
            public const string AppliesToDestructive = "@AppliesToDestructive";

            /// <summary>The lowest field sensitivity (0 to 3) a rule applies to, or NULL for any.</summary>
            public const string MinSensitivity = "@MinSensitivity";

            /// <summary>The short imperative line the model reads.</summary>
            public const string InstructionEn = "@InstructionEn";

            /// <summary>The English text shown to the user when the rule stops a step.</summary>
            public const string MessageEn = "@MessageEn";

            /// <summary>The Spanish text shown to the user when the rule stops a step.</summary>
            public const string MessageEs = "@MessageEs";

            /// <summary>The list filter: only the locked baseline rules (1) or only the staff rules (0). Never set by a change: a rule is never made locked through the API.</summary>
            public const string IsLocked = "@IsLocked";
        }

        /// <summary>
        /// Parameters of the AIProviderController procedures (usp_Provider_Manage, usp_Model_Manage and usp_TokenWeight_Manage) that no other controller uses.
        /// </summary>
        public static class AIProvider
        {
            /// <summary>The display name of a provider.</summary>
            public const string Name = "@Name";

            /// <summary>The base URL of a provider.</summary>
            public const string BaseUrl = "@BaseUrl";

            /// <summary>Parameter: the code of a new provider.</summary>
            public const string Code = "@Code";

            /// <summary>Parameter: the kind of a new provider.</summary>
            public const string Kind = "@Kind";

            /// <summary>Parameter: the size tier of a model.</summary>
            public const string SizeTier = "@SizeTier";

            /// <summary>The code the provider API knows a model by.</summary>
            public const string ModelCode = "@ModelCode";

            /// <summary>The display name of a model.</summary>
            public const string DisplayName = "@DisplayName";

            /// <summary>Whether the model supports tool calls.</summary>
            public const string SupportsTools = "@SupportsTools";

            /// <summary>Whether the model supports streaming.</summary>
            public const string SupportsStreaming = "@SupportsStreaming";

            /// <summary>Whether the model supports prompt caching.</summary>
            public const string SupportsCaching = "@SupportsCaching";

            /// <summary>Whether the model supports extended thinking.</summary>
            public const string SupportsThinking = "@SupportsThinking";

            /// <summary>The context window of a model in tokens.</summary>
            public const string ContextWindow = "@ContextWindow";

            /// <summary>The largest answer of a model in tokens.</summary>
            public const string MaxOutputTokens = "@MaxOutputTokens";

            /// <summary>The weight of an input token.</summary>
            public const string InputWeight = "@InputWeight";

            /// <summary>The weight of an output token.</summary>
            public const string OutputWeight = "@OutputWeight";

            /// <summary>The weight of a cache write token.</summary>
            public const string CacheWriteWeight = "@CacheWriteWeight";

            /// <summary>The weight of a cache read token.</summary>
            public const string CacheReadWeight = "@CacheReadWeight";
        }

        /// <summary>
        /// Parameters of the AIFaqController procedures (AIAssistant.usp_Faq_Manage and usp_Faq_Lookup, which the chat also calls) that no other controller uses. The portal, language, route and
        /// question key are Common.
        /// </summary>
        public static class AIFaq
        {
            /// <summary>The staff's canonical question of a FAQ entry.</summary>
            public const string QuestionText = "@QuestionText";

            /// <summary>The answer of a FAQ entry.</summary>
            public const string AnswerText = "@AnswerText";

            /// <summary>The tokens one answer from the FAQ is estimated to save (NULL = the platform default).</summary>
            public const string EstimatedTokensSaved = "@EstimatedTokensSaved";

            /// <summary>The JSON array of the phrases of a FAQ entry (PhraseText, PhraseKey, TokenSet) that replaces its phrase set.</summary>
            public const string PhrasesJson = "@PhrasesJson";

            /// <summary>The status of a FAQ entry (the list filter and the new status): 1 Draft, 2 Active, 3 Needs Review, 4 Retired.</summary>
            public const string Status = "@Status";

            /// <summary>The list filter: 1 only the entries that need a review, 0 only the others.</summary>
            public const string NeedsReview = "@NeedsReview";

            /// <summary>The SHA-256 of a normalized phrase as 64 hex characters (the exact lookup of the chat).</summary>
            public const string PhraseKeyHex = "@PhraseKeyHex";

            /// <summary>The most candidate phrases the keyword-overlap read returns.</summary>
            public const string MaxCandidates = "@MaxCandidates";

            /// <summary>The estimated model tokens one FAQ answer saved (the usage row of a FAQ answer).</summary>
            public const string SavedTokens = "@SavedTokens";
        }

        /// <summary>
        /// Parameters of the AIQuestionController procedure (AIAssistant.usp_QuestionStat_Manage, which the chat also calls) that no other controller uses. The portal, language, route and question
        /// key are Common.
        /// </summary>
        public static class AIQuestion
        {
            /// <summary>The screened sample question kept to help staff write a FAQ entry.</summary>
            public const string SampleQuestion = "@SampleQuestion";

            /// <summary>The latest allowed model answer kept to help staff write a FAQ entry.</summary>
            public const string SampleAnswer = "@SampleAnswer";

            /// <summary>The keywords of the sample question.</summary>
            public const string SampleTokenSet = "@SampleTokenSet";

            /// <summary>Who answered the question: 1 the model, 2 the FAQ.</summary>
            public const string AnswerSource = "@AnswerSource";

            /// <summary>1 hides the row from the top list, 0 shows it again.</summary>
            public const string IsDismissed = "@IsDismissed";

            /// <summary>The list filter: 1 only the rows with no FAQ entry made from them.</summary>
            public const string NotPromoted = "@NotPromoted";

            /// <summary>The list filter: 1 also lists the dismissed rows.</summary>
            public const string IncludeDismissed = "@IncludeDismissed";

            /// <summary>The automatic FAQ job read: the fewest times a question must have been asked.</summary>
            public const string MinAskCount = "@MinAskCount";

            /// <summary>The automatic FAQ job read: the most rows it returns.</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The automatic FAQ job read: the fewest thumbs up that make a question a candidate on thumbs alone.</summary>
            public const string MinThumbsUp = "@MinThumbsUp";

            /// <summary>Feedback record: the FAQ entry the rated answer came from.</summary>
            public const string FeedbackFaqId = "@FeedbackFaqId";

            /// <summary>Feedback record: the rating the user had before (0 none, 1 up, 2 down).</summary>
            public const string PreviousRating = "@PreviousRating";

            /// <summary>Feedback record: the rating the user has now (0 removed, 1 up, 2 down).</summary>
            public const string Rating = "@Rating";
        }

        /// <summary>
        /// Parameters of AISettingController (AIAssistant.usp_SettingOverride_Manage); the signed-in staff user goes in as Common.UserId.
        /// </summary>
        public static class AISetting
        {
            /// <summary>The code of the setting to reset (the property name of the settings class).</summary>
            public const string Code = "@Code";

            /// <summary>The JSON array of {code, value} items to save.</summary>
            public const string SettingsJson = "@SettingsJson";
        }

        /// <summary>
        /// Parameters of the data tools of the portal chat (the AIAssistant.usp_DataTool_* procedures and AIAssistant.usp_DataToolAudit_Manage; no controller uses them). The diocese, parish and user go in as
        /// Common.DioceseId, Common.ParishId and Common.UserId, the portal as Common.PortalCode and the search text as Common.Search.
        /// </summary>
        public static class AIDataTool
        {
            /// <summary>The role of the signed-in user (from the token).</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The period of a tool: today, week, month, next7 or next30.</summary>
            public const string Period = "@Period";

            /// <summary>The most rows the tool returns.</summary>
            public const string Limit = "@Limit";

            /// <summary>The comma list of the features whose Read right is asked.</summary>
            public const string FeatureIds = "@FeatureIds";

            /// <summary>The code of the tool that ran (the audit).</summary>
            public const string ToolCode = "@ToolCode";

            /// <summary>The number of rows the tool returned (the audit).</summary>
            public const string ResultRows = "@ResultRows";

            /// <summary>How long the tool took, in milliseconds (the audit).</summary>
            public const string DurationMs = "@DurationMs";
        }

        /// <summary>
        /// Parameters of the proposed changes of the chat (AIAssistant.usp_PendingAction_Manage, script 078).
        /// </summary>
        public static class AIAction
        {
            /// <summary>The assistant message the proposal follows.</summary>
            public const string MessageId = "@MessageId";

            /// <summary>The code of the action (the catalog entry).</summary>
            public const string ActionCode = "@ActionCode";

            /// <summary>The title of the proposal.</summary>
            public const string Title = "@Title";

            /// <summary>The frozen canonical payload (JSON).</summary>
            public const string PayloadJson = "@PayloadJson";

            /// <summary>The SHA-256 of the payload text.</summary>
            public const string PayloadHash = "@PayloadHash";

            /// <summary>Minutes the proposal can be approved.</summary>
            public const string Minutes = "@Minutes";

            /// <summary>The outcome status written by the completion.</summary>
            public const string Status = "@Status";

            /// <summary>The HTTP status the portal API answered.</summary>
            public const string HttpStatus = "@HttpStatus";

            /// <summary>The message the portal API answered.</summary>
            public const string ResultMessage = "@ResultMessage";

            /// <summary>The new id the portal API answered.</summary>
            public const string ResultRef = "@ResultRef";
        }

        /// <summary>
        /// Parameters of AIAssistant.usp_SecurityEvent_Manage that the AISecurityController and the chat repository use. The portal is Common.PortalCode, the organization, user and account are Common.DioceseId,
        /// Common.ParishId, Common.UserId and Common.AccountId, the reviewing staff user is Common.UpdatedBy, the event is Common.Id and the paging and search columns are Common.
        /// </summary>
        public static class AISecurity
        {
            /// <summary>The role of the user who wrote the blocked message (from the token).</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The category of the event (also a list filter).</summary>
            public const string Category = "@Category";

            /// <summary>The severity of the event (also a list filter).</summary>
            public const string Severity = "@Severity";

            /// <summary>The first part of the blocked message.</summary>
            public const string MessageExcerpt = "@MessageExcerpt";

            /// <summary>The first day of the list and summary range.</summary>
            public const string FromDate = "@FromDate";

            /// <summary>The last day of the list and summary range, included.</summary>
            public const string ToDate = "@ToDate";

            /// <summary>The review state: 1 reviewed (also a list filter), 0 reopened.</summary>
            public const string IsReviewed = "@IsReviewed";

            /// <summary>The note of the reviewer.</summary>
            public const string ReviewNote = "@ReviewNote";
        }

        /// <summary>
        /// Parameters of the AICustomerReportController procedure (AIAssistant.usp_CustomerReport_Manage) that no other controller uses. The date range is AIUsage.DateFrom and AIUsage.DateTo; the paging, search and
        /// sort columns are Common.
        /// </summary>
        public static class AICustomerReport
        {
            /// <summary>The kind of customer filter: 1 diocese, 2 parish.</summary>
            public const string TenantType = "@TenantType";

            /// <summary>The filter on the assistant switch of the customer.</summary>
            public const string IsEnabled = "@IsEnabled";

            /// <summary>The usage filter: 1 with usage in the range, 2 no usage in the range.</summary>
            public const string UsageFilter = "@UsageFilter";
        }

        /// <summary>
        /// Parameters of the AIFeedbackController procedure (AIAssistant.usp_Feedback_Manage) that no other controller uses. The date range is AIUsage.DateFrom and AIUsage.DateTo, the portal is Common.PortalCode;
        /// the paging, search and sort columns are Common.
        /// </summary>
        public static class AIFeedback
        {
            /// <summary>The rating filter: 1 thumbs up, 2 thumbs down.</summary>
            public const string Rating = "@Rating";

            /// <summary>The kind of customer filter: 1 diocese, 2 parish.</summary>
            public const string TenantType = "@TenantType";

            /// <summary>The filter on the ratings that carry a typed reason.</summary>
            public const string WithComment = "@WithComment";

            /// <summary>The question list filter: 1 learned, 2 blocked, 3 waiting.</summary>
            public const string Status = "@Status";
        }

        /// <summary>
        /// Parameters of the retention job (AIAssistant.usp_Retention_Manage) that no controller uses.
        /// </summary>
        public static class AIRetention
        {
            /// <summary>The number of rows one delete batch removes.</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The most batches one step of a run may do.</summary>
            public const string MaxBatches = "@MaxBatches";
        }
    }
}
