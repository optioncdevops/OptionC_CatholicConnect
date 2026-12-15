namespace CatholicConnect.AIAssistant.API.Constants
{
    /// <summary>
    /// Swagger text of the AIAssistant microservice. The controller description is used in
    /// <c>[SwaggerTag(AIAssistantSwaggerOperationDocs.AIAssistantControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.GetXxxSummary, Description = AIAssistantSwaggerOperationDocs.GetXxxDescription)]</c> on every action.
    /// Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c>
    /// (one sentence). The service has grown beyond one feature, so each further feature has a nested class.
    /// </summary>
    public static class AIAssistantSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string AIAssistantControllerDescription = "The AI assistant for Diocese and Parish portal users: whether the assistant is available to the signed-in user, with its name, greeting and language.";

        /// <summary>
        /// Swagger text of AIAssistantController.
        /// </summary>
        public static class AIAssistantStatus
        {
            /// <summary>Summary of GetAIAssistantStatus.</summary>
            public const string GetAIAssistantStatusSummary = "Get the assistant status";

            /// <summary>Description of GetAIAssistantStatus.</summary>
            public const string GetAIAssistantStatusDescription = "Tells the portal whether to show the assistant icon for the signed-in user (an enabled account, an allowed user and a usable key) and returns the assistant name, greeting and language; the diocese, parish and user come from the token.";
        }

        /// <summary>
        /// Swagger text of AICustomerKeyController.
        /// </summary>
        public static class AICustomerKey
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Keys page of the Acutis portal: the providers and platform keys to pick from, and entering the key of an AI customer, which is stored encrypted and never shown again. Acutis staff only.";

            /// <summary>Summary of GetAIProviderList.</summary>
            public const string GetAIProviderListSummary = "List AI providers";

            /// <summary>Description of GetAIProviderList.</summary>
            public const string GetAIProviderListDescription = "Returns the active AI providers (id, code, name and kind) for the provider picker.";

            /// <summary>Summary of GetAIPlatformKeyList.</summary>
            public const string GetAIPlatformKeyListSummary = "List platform keys";

            /// <summary>Description of GetAIPlatformKeyList.</summary>
            public const string GetAIPlatformKeyListDescription = "Returns the platform keys (id, label, provider, status, token limit, tokens used and left, and the models each key was bought for) for the platform key picker; a key value is never returned.";

            /// <summary>Summary of SaveAICustomerKey.</summary>
            public const string SaveAICustomerKeySummary = "Save a customer key";

            /// <summary>Description of SaveAICustomerKey.</summary>
            public const string SaveAICustomerKeyDescription = "Encrypts and saves the API key of an AI customer; it replaces only the customer's previous key of the same provider, so keys of other providers keep working; it may carry a token limit (total or monthly), the models the key was bought for and new model codes that are created for the provider (at most 20, each an active Medium model named after its code; an existing code is reused); the key is never returned or logged.";

            /// <summary>Summary of AddAIPlatformKey.</summary>
            public const string AddAIPlatformKeySummary = "Add a platform key";

            /// <summary>Description of AddAIPlatformKey.</summary>
            public const string AddAIPlatformKeyDescription = "Encrypts and saves a platform key (the key OptionC buys, shared by customers) for an active provider, with an optional token limit (total or monthly), the models it was bought for and new model codes that are created for the provider (at most 20, each an active Medium model named after its code; an existing code is reused); the key is stored only as cipher text and is never returned or logged.";

            /// <summary>Summary of GetAIKeyList.</summary>
            public const string GetAIKeyListSummary = "List all keys";

            /// <summary>Description of GetAIKeyList.</summary>
            public const string GetAIKeyListDescription = "Returns one page of every platform and client key with its account, provider, label, last four characters, status, token limit, tokens used and left, the models it was bought for, last validated and expiry, searched, filtered and sorted on the server; a key value is never returned.";

            /// <summary>Summary of UpdateAIKeyStatus.</summary>
            public const string UpdateAIKeyStatusSummary = "Enable or disable a key";

            /// <summary>Description of UpdateAIKeyStatus.</summary>
            public const string UpdateAIKeyStatusDescription = "Sets a key to Active or Disabled as the signed-in staff user; a key is never deleted, and any other status is refused.";

            /// <summary>Summary of UpdateAIKey.</summary>
            public const string UpdateAIKeySummary = "Edit a key";

            /// <summary>Description of UpdateAIKey.</summary>
            public const string UpdateAIKeyDescription = "Edits a key in one transaction: its label, optionally a new key value (blank keeps the stored key; a replaced key is untested and an Invalid key becomes Active again), the token limit (none, total or monthly) and the models it was bought for; the provider of a key never changes and the key value is never returned.";

            /// <summary>Summary of TestAIKey.</summary>
            public const string TestAIKeySummary = "Test a key";

            /// <summary>Description of TestAIKey.</summary>
            public const string TestAIKeyDescription = "Sends a few tokens to the provider with the key: an accepted key is marked Active, a key the provider refuses is marked Invalid, and a busy or unreachable provider leaves the status as it is; the key is never returned or logged.";
        }

        /// <summary>
        /// Swagger text of AICustomerController.
        /// </summary>
        public static class AICustomer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Customers page of the Acutis portal: the dioceses and parishes with the AI assistant, their switch, assistant text, key mode and consent record. Acutis staff only.";

            /// <summary>Summary of GetAICustomerList.</summary>
            public const string GetAICustomerListSummary = "List AI customers";

            /// <summary>Description of GetAICustomerList.</summary>
            public const string GetAICustomerListDescription = "Returns one page of the AI customers with their status, the reason for it and token balance, searched, filtered and sorted on the server.";

            /// <summary>Summary of GetAICustomerById.</summary>
            public const string GetAICustomerByIdSummary = "Get an AI customer";

            /// <summary>Description of GetAICustomerById.</summary>
            public const string GetAICustomerByIdDescription = "Returns one AI customer with its status and the reason for it, latest consent, keys (own and linked platform keys, never the key value), allowed models, the token limits of the keys and the number of allowed users.";

            /// <summary>Summary of SaveAICustomer.</summary>
            public const string SaveAICustomerSummary = "Add an AI customer";

            /// <summary>Description of SaveAICustomer.</summary>
            public const string SaveAICustomerDescription = "Adds the AI assistant for a diocese or a parish; there is one account per diocese or parish.";

            /// <summary>Summary of UpdateAICustomer.</summary>
            public const string UpdateAICustomerSummary = "Update an AI customer";

            /// <summary>Description of UpdateAICustomer.</summary>
            public const string UpdateAICustomerDescription = "Changes the switch, assistant text, allowed models and consent record of an AI customer; who the customer is never changes.";

            /// <summary>Summary of SendAICustomerTestMessage.</summary>
            public const string SendAICustomerTestMessageSummary = "Send a test message";

            /// <summary>Description of SendAICustomerTestMessage.</summary>
            public const string SendAICustomerTestMessageDescription = "Sends one short message through the access check, key and provider of an AI customer and records the usage against its account; returns the reply and the token counts. Acutis staff only.";

            /// <summary>Summary of GetAIAccountModelOptionList.</summary>
            public const string GetAIAccountModelOptionListSummary = "List models to choose from";

            /// <summary>Description of GetAIAccountModelOptionList.</summary>
            public const string GetAIAccountModelOptionListDescription = "Returns the active models of a provider, of several providers (ProviderIds) or of the providers of the usable keys of an AI customer, with their size, so staff can choose the models and the default model of a customer before or after it exists.";

            /// <summary>Summary of GetAIAccountKeyList.</summary>
            public const string GetAIAccountKeyListSummary = "List the keys of an AI customer";

            /// <summary>Description of GetAIAccountKeyList.</summary>
            public const string GetAIAccountKeyListDescription = "Returns the own client keys (history included) and the linked platform keys of an AI customer with provider, status, restricted models and the key used for its provider; never a key value.";

            /// <summary>Summary of AddAIAccountPlatformKey.</summary>
            public const string AddAIAccountPlatformKeySummary = "Link a platform key";

            /// <summary>Description of AddAIAccountPlatformKey.</summary>
            public const string AddAIAccountPlatformKeyDescription = "Links an Active platform key to an AI customer so the customer can use its provider's models; linking again is harmless.";

            /// <summary>Summary of UpdateAIAccountPlatformKey.</summary>
            public const string UpdateAIAccountPlatformKeySummary = "Switch a platform key link";

            /// <summary>Description of UpdateAIAccountPlatformKey.</summary>
            public const string UpdateAIAccountPlatformKeyDescription = "Switches the link of a platform key on or off for an AI customer; unlinking keeps the link row.";
        }

        /// <summary>
        /// Swagger text of AICustomerUserController.
        /// </summary>
        public static class AICustomerUser
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The users of an AI customer: the users inside the customer's diocese or parish that Acutis staff allow to use the assistant. Acutis staff only.";

            /// <summary>Summary of GetAICustomerUserList.</summary>
            public const string GetAICustomerUserListSummary = "List users of an AI customer";

            /// <summary>Description of GetAICustomerUserList.</summary>
            public const string GetAICustomerUserListDescription = "Returns one page of the users inside the customer's scope and whether each is allowed, searched, filtered and sorted on the server.";

            /// <summary>Summary of SaveAICustomerUsers.</summary>
            public const string SaveAICustomerUsersSummary = "Save the allowed users";

            /// <summary>Description of SaveAICustomerUsers.</summary>
            public const string SaveAICustomerUsersDescription = "Replaces the set of allowed users of an AI customer; a user left out is stopped and the history is kept.";

            /// <summary>Summary of UpdateAICustomerUser.</summary>
            public const string UpdateAICustomerUserSummary = "Allow or stop a user";

            /// <summary>Description of UpdateAICustomerUser.</summary>
            public const string UpdateAICustomerUserDescription = "Allows or stops one user of an AI customer; a user outside the customer's scope is refused.";
        }

        /// <summary>
        /// Swagger text of AIUsageController.
        /// </summary>
        public static class AIUsage
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The usage reports of the AI Usage page of the Acutis portal: every model call with its tokens and cost, and the totals per account for a period. A usage row never holds chat text. Acutis staff only.";

            /// <summary>Summary of GetAIUsageList.</summary>
            public const string GetAIUsageListSummary = "List AI usage";

            /// <summary>Description of GetAIUsageList.</summary>
            public const string GetAIUsageListDescription = "Returns one page of the model calls, filtered by account, model, status and date range and sorted on the server, with the token counts and the cost.";

            /// <summary>Summary of GetAIUsageSummary.</summary>
            public const string GetAIUsageSummarySummary = "Summarize AI usage per account";

            /// <summary>Description of GetAIUsageSummary.</summary>
            public const string GetAIUsageSummaryDescription = "Returns one page of the requests, weighted tokens and cost per account for a date range, with the totals of every matching account.";
        }

        /// <summary>
        /// Swagger text of AIProviderController.
        /// </summary>
        public static class AIProvider
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Providers and Models page of the Acutis portal: the provider catalogue (switch on or off, name, base URL), the models (no prices) and the token weights. Nothing is deleted. Acutis staff only.";

            /// <summary>Summary of GetAIProviderCatalogList.</summary>
            public const string GetAIProviderCatalogListSummary = "List the provider catalogue";

            /// <summary>Description of GetAIProviderCatalogList.</summary>
            public const string GetAIProviderCatalogListDescription = "Returns every provider with its kind, base URL, whether the service has an adapter for it, the active flag and the number of models.";

            /// <summary>Summary of UpdateAIProvider.</summary>
            public const string UpdateAIProviderSummary = "Update a provider";

            /// <summary>Description of UpdateAIProvider.</summary>
            public const string UpdateAIProviderDescription = "Switches a provider on or off and changes its display name and base URL; the base URL must be https and a public address, except for an OpenAI compatible provider.";

            /// <summary>Summary of GetAIModelList.</summary>
            public const string GetAIModelListSummary = "List models";

            /// <summary>Description of GetAIModelList.</summary>
            public const string GetAIModelListDescription = "Returns the models of a provider, or of every provider, with their size, flags, limits and active flag; a model has no price.";

            /// <summary>Summary of SaveAIModel.</summary>
            public const string SaveAIModelSummary = "Add a model";

            /// <summary>Description of SaveAIModel.</summary>
            public const string SaveAIModelDescription = "Adds a model to a provider; the code is fixed once saved and unique within the provider.";

            /// <summary>Summary of AddAIProvider.</summary>
            public const string AddAIProviderSummary = "Add a provider";

            /// <summary>Description of AddAIProvider.</summary>
            public const string AddAIProviderDescription = "Adds an OpenAI compatible provider (xAI Grok, Groq, Mistral, DeepSeek, OpenRouter, Together and the like) by name, code and https base URL; a provider is never deleted, only deactivated.";

            /// <summary>Summary of UpdateAIModel.</summary>
            public const string UpdateAIModelSummary = "Update a model";

            /// <summary>Description of UpdateAIModel.</summary>
            public const string UpdateAIModelDescription = "Changes the display name, flags, limits and active flag of a model; a model is made inactive, never deleted.";

            /// <summary>Summary of GetAITokenWeightList.</summary>
            public const string GetAITokenWeightListSummary = "List token weights";

            /// <summary>Description of GetAITokenWeightList.</summary>
            public const string GetAITokenWeightListDescription = "Returns the weight of an input, output, cache write and cache read token: the default row and the model overrides.";

            /// <summary>Summary of UpdateAITokenWeight.</summary>
            public const string UpdateAITokenWeightSummary = "Update token weights";

            /// <summary>Description of UpdateAITokenWeight.</summary>
            public const string UpdateAITokenWeightDescription = "Changes the four token weights, 0 to 10, of the default row or of one model; recorded usage keeps the weights it was charged with.";
        }

        /// <summary>
        /// Swagger text of AIChatController.
        /// </summary>
        public static class AIChat
        {
            /// <summary>Description of the AIChatController tag.</summary>
            public const string ControllerDescription = "The AI chat for Diocese and Parish portal users: send a message, start a conversation and read the user's own conversations. The assistant explains how the portal works, links to its pages and, where the user's role may read the same page, answers with data of the user's own diocese or parish through read-only tools. When Acutis staff switch it on, it can also prepare a create or add (an announcement, a vicariate) that changes nothing until the user approves it on an approval card; the approved change goes through the real portal API with the user's own rights.";

            /// <summary>Summary of SendAIChatMessage.</summary>
            public const string SendAIChatMessageSummary = "Send a chat message";

            /// <summary>Description of SendAIChatMessage.</summary>
            public const string SendAIChatMessageDescription = "Sends one message to the assistant and returns its answer, which may be built from data of the user's own diocese or parish (one or more read-only tool lookups, each a further model call). The diocese, parish, user and role come from the token; when the organization's token limit is reached the answer is the block text with isBlocked true and nothing is sent to the provider. When the assistant prepared a change for the user's approval the answer also carries its approval card (pendingAction); nothing is saved until the card is approved.";

            /// <summary>Summary of StartAIChatConversation.</summary>
            public const string StartAIChatConversationSummary = "Start a conversation";

            /// <summary>Description of StartAIChatConversation.</summary>
            public const string StartAIChatConversationDescription = "Starts an empty conversation for the signed-in user and returns its id.";

            /// <summary>Summary of ApproveAIChatAction.</summary>
            public const string ApproveAIChatActionSummary = "Approve a prepared change";

            /// <summary>Description of ApproveAIChatAction.</summary>
            public const string ApproveAIChatActionDescription = "Approves a change the assistant prepared on an approval card: the change is claimed once and then sent to the real Diocese or Parish API with the signed-in user's own sign-in token, so the portal validates it and checks the user's rights as on its own screen. The status and message are the portal's, unchanged. A second approval of the same card sends nothing and reports the stored outcome.";

            /// <summary>Summary of RejectAIChatAction.</summary>
            public const string RejectAIChatActionSummary = "Reject a prepared change";

            /// <summary>Description of RejectAIChatAction.</summary>
            public const string RejectAIChatActionDescription = "Rejects a change the assistant prepared on an approval card; nothing is sent to the portal. Only the user the card belongs to can reject it, and only while it waits.";

            /// <summary>Summary of GetAIChatActionFormList.</summary>
            public const string GetAIChatActionFormListSummary = "List the in-chat forms I can use";

            /// <summary>Description of GetAIChatActionFormList.</summary>
            public const string GetAIChatActionFormListDescription = "Returns the in-chat forms (a create or add of the Diocese or Parish portal, for example a new announcement) the signed-in user's role holds the Read/Write right for, with each field's label, kind and limits, and the forms it does not (so the chat can tell the user to ask for access). The rights are read fresh; the portal and the user come from the token.";

            /// <summary>Summary of PrepareAIChatAction.</summary>
            public const string PrepareAIChatActionSummary = "Prepare a change from a form";

            /// <summary>Description of PrepareAIChatAction.</summary>
            public const string PrepareAIChatActionDescription = "Checks the values of an in-chat form with the same rules as a change the assistant prepares itself and, when they are valid, stores the change as an approval card (nothing is saved until the card is approved). A value that is not valid is returned against its field, with no card; a role without the Read/Write right gets 403 and the notice to ask for access.";

            /// <summary>Summary of GetAIChatModelList.</summary>
            public const string GetAIChatModelListSummary = "List the models I can use";

            /// <summary>Description of GetAIChatModelList.</summary>
            public const string GetAIChatModelListDescription = "Returns the models the signed-in user can pick for the chat (the ones Acutis staff allowed for the organization, or every model of its provider), smallest first, with the default model flagged.";

            /// <summary>Summary of GetAIChatConversationList.</summary>
            public const string GetAIChatConversationListSummary = "List my conversations";

            /// <summary>Description of GetAIChatConversationList.</summary>
            public const string GetAIChatConversationListDescription = "Returns one page of the signed-in user's own conversations, newest first.";

            /// <summary>Summary of GetAIChatConversationById.</summary>
            public const string GetAIChatConversationByIdSummary = "Get a conversation";

            /// <summary>Description of GetAIChatConversationById.</summary>
            public const string GetAIChatConversationByIdDescription = "Returns one of the signed-in user's conversations with its latest messages, oldest first; another user's conversation is not found.";

            /// <summary>Summary of RenameAIChatConversation.</summary>
            public const string RenameAIChatConversationSummary = "Rename a conversation";

            /// <summary>Description of RenameAIChatConversation.</summary>
            public const string RenameAIChatConversationDescription = "Gives one of the signed-in user's conversations a new title; another user's conversation is not found.";

            /// <summary>Summary of SetAIChatConversationFavorite.</summary>
            public const string SetAIChatConversationFavoriteSummary = "Mark a conversation as a favorite";

            /// <summary>Description of SetAIChatConversationFavorite.</summary>
            public const string SetAIChatConversationFavoriteDescription = "Marks one of the signed-in user's conversations as a favorite (isFavorite true) or takes the mark away (false); favorites are listed first. Another user's conversation is not found.";

            /// <summary>Summary of ArchiveAIChatConversation.</summary>
            public const string ArchiveAIChatConversationSummary = "Remove a conversation from the history";

            /// <summary>Description of ArchiveAIChatConversation.</summary>
            public const string ArchiveAIChatConversationDescription = "Hides one of the signed-in user's conversations from the history; the text is removed later by the retention job; another user's conversation is not found.";

            /// <summary>Summary of SaveAIChatFeedback.</summary>
            public const string SaveAIChatFeedbackSummary = "Rate an answer";

            /// <summary>Description of SaveAIChatFeedback.</summary>
            public const string SaveAIChatFeedbackDescription = "Saves the signed-in user's thumbs up or down (and an optional short reason for a thumbs down) for one answer of their own conversation; a rating of 0 removes it.";
        }

        /// <summary>
        /// Swagger text of AIKnowledgeController.
        /// </summary>
        public static class AIKnowledge
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Knowledge page of the Acutis portal: review, edit and publish what the assistant knows about each portal. A catalog version is a Draft until staff publish it; only the Published version is read by the chat. Acutis staff only.";

            /// <summary>Summary of GetAIKnowledgeVersionList.</summary>
            public const string GetAIKnowledgeVersionListSummary = "List knowledge versions";

            /// <summary>Description of GetAIKnowledgeVersionList.</summary>
            public const string GetAIKnowledgeVersionListDescription = "Returns one page of the knowledge catalog versions (Draft, Published, Archived, Discarded) of one or every portal, searched by build label, filtered and sorted on the server.";

            /// <summary>Summary of GetAIKnowledgePageList.</summary>
            public const string GetAIKnowledgePageListSummary = "List knowledge pages";

            /// <summary>Description of GetAIKnowledgePageList.</summary>
            public const string GetAIKnowledgePageListDescription = "Returns one page of the pages of a catalog version (the portal menu tree with the size of each pack), searched by title or route, filtered by parent and sorted on the server.";

            /// <summary>Summary of GetAIKnowledgePageById.</summary>
            public const string GetAIKnowledgePageByIdSummary = "Get a knowledge page";

            /// <summary>Description of GetAIKnowledgePageById.</summary>
            public const string GetAIKnowledgePageByIdDescription = "Returns one page of a catalog version with its texts, the pack the model reads, its fields with their sensitivity, its actions with their endpoints, its file rules and its related pages.";

            /// <summary>Summary of GetAIKnowledgeDiff.</summary>
            public const string GetAIKnowledgeDiffSummary = "Compare a version with the published one";

            /// <summary>Description of GetAIKnowledgeDiff.</summary>
            public const string GetAIKnowledgeDiffDescription = "Returns the counts of added, changed and removed pages and glossary terms of a version against the Published version of its portal, and one page of the changed pages.";

            /// <summary>Summary of GetAIKnowledgePageChangedLines.</summary>
            public const string GetAIKnowledgePageChangedLinesSummary = "List the changed lines of a page";

            /// <summary>Description of GetAIKnowledgePageChangedLines.</summary>
            public const string GetAIKnowledgePageChangedLinesDescription = "Returns the pack lines of one page that were added or removed compared with the Published page.";

            /// <summary>Summary of GetAIKnowledgeGlossaryList.</summary>
            public const string GetAIKnowledgeGlossaryListSummary = "List glossary terms";

            /// <summary>Description of GetAIKnowledgeGlossaryList.</summary>
            public const string GetAIKnowledgeGlossaryListDescription = "Returns one page of the glossary of a catalog version (a Draft under review), or of the Published version of a portal, searched by the start of the English or Spanish term.";

            /// <summary>Summary of GetAIKnowledgeFreshness.</summary>
            public const string GetAIKnowledgeFreshnessSummary = "Get the knowledge freshness";

            /// <summary>Description of GetAIKnowledgeFreshness.</summary>
            public const string GetAIKnowledgeFreshnessDescription = "Returns, for every active portal, how far the live menu and the FAQ are ahead of the Published catalog: the pages not covered, orphaned or thin, the FAQ entries to review, the Published version and the age of the open draft.";

            /// <summary>Summary of GetAIKnowledgeFreshnessList.</summary>
            public const string GetAIKnowledgeFreshnessListSummary = "List out of date pages";

            /// <summary>Description of GetAIKnowledgeFreshnessList.</summary>
            public const string GetAIKnowledgeFreshnessListDescription = "Returns one page of the pages that need work in the catalog (not covered, orphaned or thin) with the reason, filtered by portal and kind and sorted on the server.";

            /// <summary>Summary of CreateAIKnowledgeDraft.</summary>
            public const string CreateAIKnowledgeDraftSummary = "Create a knowledge draft";

            /// <summary>Description of CreateAIKnowledgeDraft.</summary>
            public const string CreateAIKnowledgeDraftDescription = "Creates the Draft of a portal, empty or as a copy of its Published version; a portal has at most one open Draft.";

            /// <summary>Summary of SaveAIKnowledgeTerm.</summary>
            public const string SaveAIKnowledgeTermSummary = "Save a glossary term";

            /// <summary>Description of SaveAIKnowledgeTerm.</summary>
            public const string SaveAIKnowledgeTermDescription = "Adds a glossary term to a Draft, or changes the term with the same English text; only a Draft can be changed.";

            /// <summary>Summary of PublishAIKnowledgeVersion.</summary>
            public const string PublishAIKnowledgeVersionSummary = "Publish a knowledge draft";

            /// <summary>Description of PublishAIKnowledgeVersion.</summary>
            public const string PublishAIKnowledgeVersionDescription = "Publishes a Draft in one transaction: it becomes the version the chat reads and the previous Published version is archived. A Draft with no pages, with problems, or identical to the Published version is refused.";

            /// <summary>Summary of DiscardAIKnowledgeDraft.</summary>
            public const string DiscardAIKnowledgeDraftSummary = "Discard a knowledge draft";

            /// <summary>Description of DiscardAIKnowledgeDraft.</summary>
            public const string DiscardAIKnowledgeDraftDescription = "Discards a Draft; its rows are kept for the record. A Published or archived version is never discarded.";

            /// <summary>Summary of UpdateAIKnowledgePage.</summary>
            public const string UpdateAIKnowledgePageSummary = "Edit a knowledge page";

            /// <summary>Description of UpdateAIKnowledgePage.</summary>
            public const string UpdateAIKnowledgePageDescription = "Changes the Spanish title and the English and Spanish purpose text of one page of a Draft; the pack of the page is rendered again.";

            /// <summary>Summary of UpdateAIKnowledgeFieldSensitivity.</summary>
            public const string UpdateAIKnowledgeFieldSensitivitySummary = "Change a field sensitivity";

            /// <summary>Description of UpdateAIKnowledgeFieldSensitivity.</summary>
            public const string UpdateAIKnowledgeFieldSensitivityDescription = "Changes the sensitivity (0 none, 1 personal, 2 sensitive, 3 restricted) of one field of a Draft page; the change is audited and the pack of the page is rendered again.";
        }

        /// <summary>
        /// Swagger text of AIRuleController.
        /// </summary>
        public static class AIRule
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Rules page of the Acutis portal: the guardrail rules of the assistant. The locked baseline rules can be read but never changed, switched off or deleted; staff rules can be added, edited and switched on or off. Rules are global (never per customer). Acutis staff only.";

            /// <summary>Summary of GetAIRuleList.</summary>
            public const string GetAIRuleListSummary = "List rules";

            /// <summary>Description of GetAIRuleList.</summary>
            public const string GetAIRuleListDescription = "Returns one page of the guardrail rules, locked rules first, searched by the start of the code, filtered by category, effect, subject, portal, active and locked, and sorted on the server.";

            /// <summary>Summary of GetAIRuleById.</summary>
            public const string GetAIRuleByIdSummary = "Get a rule";

            /// <summary>Description of GetAIRuleById.</summary>
            public const string GetAIRuleByIdDescription = "Returns one rule with its instruction, its user messages and its audit columns.";

            /// <summary>Summary of GetAIRuleHistoryList.</summary>
            public const string GetAIRuleHistoryListSummary = "List the history of a rule";

            /// <summary>Description of GetAIRuleHistoryList.</summary>
            public const string GetAIRuleHistoryListDescription = "Returns one page of the append-only history of a rule, newest first: every change and every refused attempt to change a locked rule.";

            /// <summary>Summary of GetAIRulesPack.</summary>
            public const string GetAIRulesPackSummary = "Preview the rules pack";

            /// <summary>Description of GetAIRulesPack.</summary>
            public const string GetAIRulesPackDescription = "Returns the rules pack of the active rules of a portal, exactly as the model reads it, with its legend and size.";

            /// <summary>Summary of SaveAIRule.</summary>
            public const string SaveAIRuleSummary = "Add a rule";

            /// <summary>Description of SaveAIRule.</summary>
            public const string SaveAIRuleDescription = "Adds a staff rule. A rule added here is never locked and is global (at most for one portal); a code that already exists is refused.";

            /// <summary>Summary of UpdateAIRule.</summary>
            public const string UpdateAIRuleSummary = "Change a rule";

            /// <summary>Description of UpdateAIRule.</summary>
            public const string UpdateAIRuleDescription = "Changes a staff rule. A locked rule is refused with 403 and the attempt is recorded in its history.";

            /// <summary>Summary of UpdateAIRuleStatus.</summary>
            public const string UpdateAIRuleStatusSummary = "Switch a rule on or off";

            /// <summary>Description of UpdateAIRuleStatus.</summary>
            public const string UpdateAIRuleStatusDescription = "Activates or deactivates a staff rule; a rule is never deleted. A locked rule is refused with 403 and the attempt is recorded in its history.";
        }

        /// <summary>
        /// Swagger text of AIFaqController.
        /// </summary>
        public static class AIFaq
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The FAQ answer store of the AI FAQ page of the Acutis portal: staff-approved questions and answers the chat gives from the database with no model tokens, per portal, page and language. An entry is never deleted (it is retired); every answer is screened with the safety rules of the chat. Acutis staff only.";

            /// <summary>Summary of GetAIFaqList.</summary>
            public const string GetAIFaqListSummary = "List FAQ entries";

            /// <summary>Description of GetAIFaqList.</summary>
            public const string GetAIFaqListDescription = "Returns one page of the FAQ entries, newest first, searched by the start of the question, filtered by portal, page, language, status and needs-review, and sorted on the server; an Active entry written against an older knowledge version of its portal is flagged for review.";

            /// <summary>Summary of GetAIFaqById.</summary>
            public const string GetAIFaqByIdSummary = "Get a FAQ entry";

            /// <summary>Description of GetAIFaqById.</summary>
            public const string GetAIFaqByIdDescription = "Returns one FAQ entry with its answer, its other phrasings, its hit counters and its audit columns.";

            /// <summary>Summary of AddAIFaq.</summary>
            public const string AddAIFaqSummary = "Add a FAQ entry";

            /// <summary>Description of AddAIFaq.</summary>
            public const string AddAIFaqDescription = "Adds a FAQ entry as a Draft with its other phrasings; the answer is screened with the safety rules of the chat, and a question or phrase that already exists in the portal, page and language is refused.";

            /// <summary>Summary of UpdateAIFaq.</summary>
            public const string UpdateAIFaqSummary = "Change a FAQ entry";

            /// <summary>Description of UpdateAIFaq.</summary>
            public const string UpdateAIFaqDescription = "Changes a FAQ entry and replaces its other phrasings; the answer is screened again, and saving marks the entry as reviewed against the current Published knowledge version of its portal.";

            /// <summary>Summary of UpdateAIFaqStatus.</summary>
            public const string UpdateAIFaqStatusSummary = "Change the status of a FAQ entry";

            /// <summary>Description of UpdateAIFaqStatus.</summary>
            public const string UpdateAIFaqStatusDescription = "Sets a FAQ entry to Draft, Active, Needs Review or Retired; only an Active entry answers in the chat, and activating screens the answer with the safety rules of the chat. An entry is never deleted.";
        }

        /// <summary>
        /// Swagger text of AIQuestionController.
        /// </summary>
        public static class AIQuestion
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The top questions of the AI FAQ page of the Acutis portal: what portal users ask the assistant, counted per portal, page and language with no user or organization attached, so staff can turn the most asked questions into FAQ entries. A question is dismissed, never deleted. Acutis staff only.";

            /// <summary>Summary of GetAIQuestionList.</summary>
            public const string GetAIQuestionListSummary = "List top questions";

            /// <summary>Description of GetAIQuestionList.</summary>
            public const string GetAIQuestionListDescription = "Returns one page of the asked questions, the most asked first, searched by the start of the sample question, filtered by portal, page, language, not yet promoted and dismissed, and sorted on the server.";

            /// <summary>Summary of GetAIQuestionById.</summary>
            public const string GetAIQuestionByIdSummary = "Get a top question";

            /// <summary>Description of GetAIQuestionById.</summary>
            public const string GetAIQuestionByIdDescription = "Returns one asked question with its counts and its sample answer; the samples are cleared by the retention job after the chat text retention days while the counts stay.";

            /// <summary>Summary of PromoteAIQuestion.</summary>
            public const string PromoteAIQuestionSummary = "Make a FAQ entry from a question";

            /// <summary>Description of PromoteAIQuestion.</summary>
            public const string PromoteAIQuestionDescription = "Creates a Draft FAQ entry from the sample question and the sample answer of an asked question and links the two; the entry answers only after staff activate it.";

            /// <summary>Summary of DismissAIQuestion.</summary>
            public const string DismissAIQuestionSummary = "Dismiss a top question";

            /// <summary>Description of DismissAIQuestion.</summary>
            public const string DismissAIQuestionDescription = "Hides an asked question from the top list, or shows it again; nothing is deleted.";
        }

        /// <summary>
        /// Swagger text of AICustomerReportController.
        /// </summary>
        public static class AICustomerReport
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Customer Report page of the Acutis portal: every AI customer (diocese or parish), also those with no usage, with the assistant switch, the allowed and the active users, the requests and tokens of a date range, the thumbs, the key limit and the last use, with the totals of every matching customer. A row never holds chat text. Acutis staff only.";

            /// <summary>Summary of GetAICustomerReport.</summary>
            public const string GetAICustomerReportSummary = "Report AI customers";

            /// <summary>Description of GetAICustomerReport.</summary>
            public const string GetAICustomerReportDescription = "Returns one page of the AI customers for a date range (whole UTC days, both included, at most 400 days), filtered by kind of customer, assistant switch, usage and customer name prefix and sorted on the allowed columns, with the total count and the totals of every matching customer; every filter, the sort and the paging run in SQL.";
        }

        /// <summary>
        /// Swagger text of AIFeedbackController.
        /// </summary>
        public static class AIFeedback
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Feedback page of the Acutis portal: the thumbs up and down the chat answers received, with the customer, the user, the page and the typed reason, and the questions the thumbs touched with their learning status (learned, blocked or waiting). No result holds the question or the answer of a chat. Acutis staff only.";

            /// <summary>Summary of GetAIFeedbackSummary.</summary>
            public const string GetAIFeedbackSummarySummary = "Summarize AI feedback";

            /// <summary>Description of GetAIFeedbackSummary.</summary>
            public const string GetAIFeedbackSummaryDescription = "Returns the number of ratings, the thumbs up and down, the helpful share, the ratings with a reason, the thumbs of each portal, the questions already learned that hold a thumbs up and the FAQ entries a thumbs down moved to Needs Review, for a date range and optionally one portal.";

            /// <summary>Summary of GetAIFeedbackList.</summary>
            public const string GetAIFeedbackListSummary = "List AI feedback";

            /// <summary>Description of GetAIFeedbackList.</summary>
            public const string GetAIFeedbackListDescription = "Returns one page of the ratings in a date range (whole UTC days, both included, at most 400 days), filtered by rating, kind of customer, portal, reason and customer name prefix and sorted on the allowed columns; never the question or the answer of the chat.";

            /// <summary>Summary of GetAIFeedbackQuestionList.</summary>
            public const string GetAIFeedbackQuestionListSummary = "List questions with feedback";

            /// <summary>Description of GetAIFeedbackQuestionList.</summary>
            public const string GetAIFeedbackQuestionListDescription = "Returns one page of the questions that received at least one thumb, filtered by portal, learning status and sample question prefix and sorted on the allowed columns, with the screened sample question and answer of the question statistic.";
        }

        /// <summary>
        /// Swagger text of AISecurityController.
        /// </summary>
        public static class AISecurity
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Security page of the Acutis portal: the chat requests the assistant's rules blocked as forbidden attempts (work on the database, a change of security settings or of the assistant's rules, another organization's information, harmful requests), with the user, the diocese or parish, the time, the category and an excerpt of the message, so staff can see and review them. Staff only; nothing is deleted.";

            /// <summary>Summary of GetAISecurityEventList.</summary>
            public const string GetAISecurityEventListSummary = "List blocked requests";

            /// <summary>Description of GetAISecurityEventList.</summary>
            public const string GetAISecurityEventListDescription = "Returns one page of the blocked chat requests, the newest first, in a date range (whole UTC days, both included), searched by the user, the organization or the message excerpt, filtered by category, severity, portal and review state, and sorted on the allowed columns; every filter and the sort run in SQL.";

            /// <summary>Summary of GetAISecuritySummary.</summary>
            public const string GetAISecuritySummarySummary = "Summarize blocked requests";

            /// <summary>Description of GetAISecuritySummary.</summary>
            public const string GetAISecuritySummaryDescription = "Returns the totals (all, not yet reviewed, High, Medium and Low), the number of requests per category and the ten users with most blocked requests, for the same date range and portal as the list.";

            /// <summary>Summary of ReviewAISecurityEvent.</summary>
            public const string ReviewAISecurityEventSummary = "Review a blocked request";

            /// <summary>Description of ReviewAISecurityEvent.</summary>
            public const string ReviewAISecurityEventDescription = "Marks a blocked request reviewed, or reopens it, with an optional note; the signed-in staff user and the time are kept. Nothing is deleted.";
        }

        /// <summary>
        /// Swagger text of AISettingController.
        /// </summary>
        public static class AISetting
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Settings page of the Acutis portal: the tuning values of the AI chat (answer size, history, limits, provider calls, FAQ, cache and the retention job) kept in the database, common to every provider and key. A stored value beats appsettings, which beats the code default. The three security pins (allowed provider hosts, allowed reply hosts and the Anthropic address) stay in appsettings and are not part of this page. Acutis staff only.";

            /// <summary>Summary of GetAISettingList.</summary>
            public const string GetAISettingListSummary = "List settings";

            /// <summary>Description of GetAISettingList.</summary>
            public const string GetAISettingListDescription = "Returns every setting with its group, label, description, type, limits, current value, default, whether it is stored in the database and whether the running service uses a change without a restart.";

            /// <summary>Summary of UpdateAISettings.</summary>
            public const string UpdateAISettingsSummary = "Save settings";

            /// <summary>Description of UpdateAISettings.</summary>
            public const string UpdateAISettingsDescription = "Saves the settings that were changed, all or nothing. Every code and value is checked against the catalog (type and range); a code that is not in the catalog, including the security pins, is refused with 400.";

            /// <summary>Summary of ResetAISetting.</summary>
            public const string ResetAISettingSummary = "Reset a setting";

            /// <summary>Description of ResetAISetting.</summary>
            public const string ResetAISettingDescription = "Removes the stored value of one setting, so it uses the appsettings value or the code default again.";

            /// <summary>Summary of ResetAISettingList.</summary>
            public const string ResetAISettingListSummary = "Reset all settings";

            /// <summary>Description of ResetAISettingList.</summary>
            public const string ResetAISettingListDescription = "Removes every stored value, so every setting uses the appsettings value or the code default again.";
        }
    }
}
