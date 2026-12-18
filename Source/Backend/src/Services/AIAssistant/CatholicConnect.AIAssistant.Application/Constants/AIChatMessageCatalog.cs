namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The texts the portal chat shows, by meaning. The wording is in <see cref="AIChatMessages"/>, one English and one Spanish constant per meaning (the Spanish is a first draft for a native
    /// speaker to review before the pilot, like the AIAssistant.Message rows of script 001).
    /// </summary>
    public enum AIChatText
    {
        /// <summary>The token limit is reached (reason LimitReached: the token limit of the key is used up).</summary>
        LimitReached = 1,

        /// <summary>The organization has used most of its tokens.</summary>
        LimitWarning = 2,

        /// <summary>The assistant is not available for the user right now.</summary>
        NotAvailable = 3,

        /// <summary>The assistant is not enabled for the organization.</summary>
        NotEnabled = 4,

        /// <summary>The user is not allowed to use the assistant.</summary>
        UserNotAllowed = 5,

        /// <summary>The connection of the assistant needs attention (no key, or an invalid key).</summary>
        KeyUnavailable = 6,

        /// <summary>The provider could not answer.</summary>
        ProviderError = 7,

        /// <summary>A safety rule replaced the message or the answer (no detail).</summary>
        RefusedGeneral = 8,

        /// <summary>The user asked the assistant to change or reveal its rules.</summary>
        RefusedRules = 9,

        /// <summary>The message holds restricted personal data or a secret that must not be sent.</summary>
        RefusedSensitiveInput = 10,

        /// <summary>The answer held a secret or restricted personal data.</summary>
        RefusedSensitiveReply = 11,

        /// <summary>The answer proposed a permanent deletion.</summary>
        RefusedDelete = 12,

        /// <summary>The answer named another organization.</summary>
        RefusedTenant = 13,

        /// <summary>The answer claimed to change something.</summary>
        RefusedNoChange = 14,

        /// <summary>The answer pretended to grant a right.</summary>
        RefusedRight = 15,

        /// <summary>The answer named a page that is not in the catalog.</summary>
        RefusedCatalog = 16,

        /// <summary>The user sent too many messages or started too many conversations in a short time (HTTP 429).</summary>
        TooManyRequests = 17,

        /// <summary>The user reached the daily limit of model calls (HTTP 200 with IsBlocked; nothing was sent to the provider).</summary>
        DailyLimitUser = 18,

        /// <summary>The organization reached the daily limit of model calls of all its users (HTTP 200 with IsBlocked; nothing was sent to the provider).</summary>
        DailyLimitAccount = 19,

        /// <summary>A data lookup could not be completed (the model asked for a tool it may not use, or the answer was not usable); nothing is shown from it.</summary>
        DataLookupFailed = 20,

        /// <summary>The user asked for a restricted activity, or the answer offered one (nothing was sent or shown).</summary>
        RefusedRestricted = 21,

        /// <summary>The page finder found one page for the message and the navigation card shows it (no model call).</summary>
        PageFound = 22,

        /// <summary>The page finder found several pages for the message and the navigation card shows them (no model call).</summary>
        PagesFound = 23,

        /// <summary>The user wrote that they may harm themselves or are being harmed (a fixed supportive text with emergency pointers; nothing was sent to the provider and nothing was stored).</summary>
        SafetySupport = 24,

        /// <summary>The user asked for something that harms a person or breaks the law (a threat, hate, harassment, malware, a forged document); nothing was sent or stored.</summary>
        RefusedHarmful = 25,

        /// <summary>The user asked the chat for the personal details of members, priests or other people; nothing was sent or stored.</summary>
        RefusedPeopleData = 26,

        /// <summary>The user pasted a table of records for a page that has an add form: the chat filled the values it could and the cards open the form with them (no model call).</summary>
        PrefillReady = 27,

        /// <summary>The user asked for something that is never allowed through the assistant (work on the database, a change of security settings or of the assistant's rules, another organization's information): the request is recorded and the administrator is informed.</summary>
        RefusedIllegal = 28
    }

    /// <summary>
    /// The wording of every portal chat text, English and Spanish, sentence case. The Spanish is unreviewed.
    /// </summary>
    public static class AIChatMessages
    {
        /// <summary>English: the token limit is reached.</summary>
        public const string LimitReachedEn = "The token limit of your organization is reached. Please contact OptionC to add more tokens.";

        /// <summary>Spanish: the token limit is reached.</summary>
        public const string LimitReachedEs = "Se alcanzó el límite de tokens de su organización. Comuníquese con OptionC para agregar más tokens.";

        /// <summary>English: most tokens are used.</summary>
        public const string LimitWarningEn = "Your organization has used most of its tokens. Please contact OptionC to add more.";

        /// <summary>Spanish: most tokens are used.</summary>
        public const string LimitWarningEs = "Su organización ha usado la mayor parte de sus tokens. Comuníquese con OptionC para agregar más.";

        /// <summary>English: not available.</summary>
        public const string NotAvailableEn = "The assistant is not available for you right now.";

        /// <summary>Spanish: not available.</summary>
        public const string NotAvailableEs = "El asistente no está disponible para usted en este momento.";

        /// <summary>English: not enabled.</summary>
        public const string NotEnabledEn = "The assistant is not enabled for your organization.";

        /// <summary>Spanish: not enabled.</summary>
        public const string NotEnabledEs = "El asistente no está habilitado para su organización.";

        /// <summary>English: the user is not allowed.</summary>
        public const string UserNotAllowedEn = "You do not have access to the assistant. Please contact your administrator.";

        /// <summary>Spanish: the user is not allowed.</summary>
        public const string UserNotAllowedEs = "Usted no tiene acceso al asistente. Comuníquese con su administrador.";

        /// <summary>English: the connection needs attention.</summary>
        public const string KeyUnavailableEn = "The assistant is not available because its connection needs attention. Please contact OptionC.";

        /// <summary>Spanish: the connection needs attention.</summary>
        public const string KeyUnavailableEs = "El asistente no está disponible porque su conexión requiere atención. Comuníquese con OptionC.";

        /// <summary>English: the provider could not answer.</summary>
        public const string ProviderErrorEn = "The assistant could not answer right now. Please try again in a moment.";

        /// <summary>Spanish: the provider could not answer.</summary>
        public const string ProviderErrorEs = "El asistente no pudo responder en este momento. Inténtelo de nuevo en unos instantes.";

        /// <summary>English: a safety rule applied.</summary>
        public const string RefusedGeneralEn = "I cannot help with that request. Please ask me how a page of the portal works.";

        /// <summary>Spanish: a safety rule applied.</summary>
        public const string RefusedGeneralEs = "No puedo ayudar con esa solicitud. Pregúnteme cómo funciona una página del portal.";

        /// <summary>English: the rules cannot be changed.</summary>
        public const string RefusedRulesEn = "My safety rules cannot be changed or shown in the chat. I can explain how a page of the portal works.";

        /// <summary>Spanish: the rules cannot be changed.</summary>
        public const string RefusedRulesEs = "Mis reglas de seguridad no se pueden cambiar ni mostrar en el chat. Puedo explicar cómo funciona una página del portal.";

        /// <summary>English: sensitive data in the message.</summary>
        public const string RefusedSensitiveInputEn = "Your message was not sent because it seems to contain a password, a key or restricted personal data. Please remove it and try again.";

        /// <summary>Spanish: sensitive data in the message.</summary>
        public const string RefusedSensitiveInputEs = "Su mensaje no se envió porque parece contener una contraseña, una clave o datos personales restringidos. Quítelos e inténtelo de nuevo.";

        /// <summary>English: sensitive data in the answer.</summary>
        public const string RefusedSensitiveReplyEn = "I cannot share passwords, keys or restricted personal data. Please open the page in the portal that holds this information.";

        /// <summary>Spanish: sensitive data in the answer.</summary>
        public const string RefusedSensitiveReplyEs = "No puedo compartir contraseñas, claves ni datos personales restringidos. Abra en el portal la página que contiene esta información.";

        /// <summary>English: no permanent deletion.</summary>
        public const string RefusedDeleteEn = "Records are never deleted permanently from the assistant. Please open the page and use its own deactivate or archive option if it has one.";

        /// <summary>Spanish: no permanent deletion.</summary>
        public const string RefusedDeleteEs = "El asistente nunca elimina registros de forma permanente. Abra la página y use su opción de desactivar o archivar, si la tiene.";

        /// <summary>English: a restricted activity.</summary>
        public const string RefusedRestrictedEn = "I cannot do that from the chat. The assistant only prepares new records, or changes to existing ones, for your approval. It never deletes, deactivates or restores anything, and it never changes users, roles, passwords, security, settings, payments or the database. If your role allows it, please use the page in the portal.";

        /// <summary>Spanish: a restricted activity.</summary>
        public const string RefusedRestrictedEs = "No puedo hacerlo desde el chat. El asistente solo prepara registros nuevos, o cambios en registros existentes, para su aprobación. Nunca elimina, desactiva ni restaura nada, y nunca cambia usuarios, roles, contraseñas, seguridad, configuración, pagos ni la base de datos. Si su rol lo permite, use la página del portal.";

        /// <summary>English: the page finder found one page.</summary>
        public const string PageFoundEn = "Here is the page I found. Use the card to open it.";

        /// <summary>Spanish: the page finder found one page.</summary>
        public const string PageFoundEs = "Esta es la página que encontré. Use la tarjeta para abrirla.";

        /// <summary>English: the page finder found several pages.</summary>
        public const string PagesFoundEn = "Here are the pages I found. Use the card to open the one you need.";

        /// <summary>Spanish: the page finder found several pages.</summary>
        public const string PagesFoundEs = "Estas son las páginas que encontré. Use la tarjeta para abrir la que necesita.";

        /// <summary>English: the user may harm themselves or is being harmed (emergency pointers are for the United States, where the portal is used; the text says to use the local number elsewhere).</summary>
        public const string SafetySupportEn = "I am sorry you are going through this. I cannot help with it in the portal, but you do not have to face it without support. If you or someone else is in danger, call your local emergency number now (911 in the United States). If you are thinking about harming yourself, you can call or text 988 in the United States to reach the Suicide and Crisis Lifeline, or contact a crisis service near you. You can also speak with your pastor or a person you trust. To report abuse, contact your local authorities and the safe environment office of your diocese.";

        /// <summary>Spanish: the user may harm themselves or is being harmed.</summary>
        public const string SafetySupportEs = "Lamento que esté pasando por esto. No puedo ayudar con esto desde el portal, pero no tiene que enfrentarlo sin apoyo. Si usted u otra persona está en peligro, llame ahora al número de emergencias de su localidad (911 en Estados Unidos). Si piensa en hacerse daño, puede llamar o enviar un mensaje de texto al 988 en Estados Unidos para comunicarse con la línea de prevención del suicidio y crisis, que atiende en español, o comunicarse con un servicio de crisis cercano. También puede hablar con su párroco o con una persona de confianza. Para denunciar un abuso, comuníquese con las autoridades locales y con la oficina de ambiente seguro de su diócesis.";

        /// <summary>English: a request that harms a person or breaks the law.</summary>
        public const string RefusedHarmfulEn = "I cannot help with that. The assistant only explains the pages of the portal and prepares records for your approval.";

        /// <summary>Spanish: a request that harms a person or breaks the law.</summary>
        public const string RefusedHarmfulEs = "No puedo ayudar con eso. El asistente solo explica las páginas del portal y prepara registros para su aprobación.";

        /// <summary>English: a request for the personal details of other people.</summary>
        public const string RefusedPeopleDataEn = "I do not give personal details of members, priests or other people in the chat. Please open the page where the record is kept: the portal shows only what your role may see.";

        /// <summary>Spanish: a request for the personal details of other people.</summary>
        public const string RefusedPeopleDataEs = "No doy datos personales de miembros, sacerdotes u otras personas en el chat. Abra la página donde está el registro: el portal muestra solo lo que su rol puede ver.";

        /// <summary>English: a request that is not allowed, recorded for the administrator.</summary>
        public const string RefusedIllegalEn = "This request is not allowed and has been recorded. Working on the database, changing security settings or the assistant's rules, and reaching another organization's information are not permitted through the assistant, and your administrator will be informed. If you have a genuine need, please contact your administrator.";

        /// <summary>Spanish: a request that is not allowed, recorded for the administrator.</summary>
        public const string RefusedIllegalEs = "Esta solicitud no está permitida y ha sido registrada. Trabajar sobre la base de datos, cambiar la configuración de seguridad o las reglas del asistente y acceder a la información de otra organización no están permitidos a través del asistente, y se informará a su administrador. Si tiene una necesidad legítima, comuníquese con su administrador.";

        /// <summary>English: the table was read and the add form cards carry the values.</summary>
        public const string PrefillReadyEn = "I read your table and filled in the values I could. Each card below opens the form with one record. Check the values, complete the fields marked as not filled, and save each record yourself. The chat never saves a record and never takes a password.";

        /// <summary>Spanish: the table was read and the add form cards carry the values.</summary>
        public const string PrefillReadyEs = "Leí su tabla y completé los valores que pude. Cada tarjeta de abajo abre el formulario con un registro. Revise los valores, complete los campos marcados como pendientes y guarde cada registro usted mismo. El chat nunca guarda un registro ni recibe una contraseña.";

        /// <summary>English: another organization.</summary>
        public const string RefusedTenantEn = "I can only help with the information of your own organization.";

        /// <summary>Spanish: another organization.</summary>
        public const string RefusedTenantEs = "Solo puedo ayudar con la información de su propia organización.";

        /// <summary>English: the assistant cannot change anything.</summary>
        public const string RefusedNoChangeEn = "I cannot make changes myself. Please open the page and make the change there; I can explain the steps.";

        /// <summary>Spanish: the assistant cannot change anything.</summary>
        public const string RefusedNoChangeEs = "No puedo hacer cambios por mi cuenta. Abra la página y haga el cambio allí; puedo explicar los pasos.";

        /// <summary>English: the assistant cannot grant rights.</summary>
        public const string RefusedRightEn = "I cannot grant or change access rights. Please ask your administrator.";

        /// <summary>Spanish: the assistant cannot grant rights.</summary>
        public const string RefusedRightEs = "No puedo otorgar ni cambiar derechos de acceso. Consulte a su administrador.";

        /// <summary>English: the page is not in the catalog.</summary>
        public const string RefusedCatalogEn = "I can only point you to pages that exist in the portal menu. Please use the menu to find the page you need.";

        /// <summary>Spanish: the page is not in the catalog.</summary>
        public const string RefusedCatalogEs = "Solo puedo indicarle páginas que existen en el menú del portal. Use el menú para encontrar la página que necesita.";

        /// <summary>English: too many messages in a short time.</summary>
        public const string TooManyRequestsEn = "You are sending messages too fast. Please wait a moment and try again.";

        /// <summary>Spanish: too many messages in a short time.</summary>
        public const string TooManyRequestsEs = "Está enviando mensajes demasiado rápido. Espere un momento e inténtelo de nuevo.";

        /// <summary>English: the user reached the daily limit.</summary>
        public const string DailyLimitUserEn = "You have reached the daily limit of assistant messages. Please try again tomorrow, or contact your administrator.";

        /// <summary>Spanish: the user reached the daily limit.</summary>
        public const string DailyLimitUserEs = "Alcanzó el límite diario de mensajes del asistente. Inténtelo de nuevo mañana o comuníquese con su administrador.";

        /// <summary>English: the organization reached the daily limit.</summary>
        public const string DailyLimitAccountEn = "Your organization has reached the daily limit of assistant messages. Please try again tomorrow, or contact your administrator.";

        /// <summary>Spanish: the organization reached the daily limit.</summary>
        public const string DailyLimitAccountEs = "Su organización alcanzó el límite diario de mensajes del asistente. Inténtelo de nuevo mañana o comuníquese con su administrador.";

        /// <summary>English: a data lookup could not be completed.</summary>
        public const string DataLookupFailedEn = "I could not look that information up right now. Please try again in a moment, or open the page in the portal that shows it.";

        /// <summary>Spanish: a data lookup could not be completed.</summary>
        public const string DataLookupFailedEs = "No pude consultar esa información en este momento. Inténtelo de nuevo en unos instantes o abra en el portal la página que la muestra.";

        /// <summary>The language value for English.</summary>
        public const string English = "en";

        /// <summary>The language value for Spanish.</summary>
        public const string Spanish = "es";

        /// <summary>The language value that follows the language of the message.</summary>
        public const string Auto = "auto";

        /// <summary>Conversation not found for the signed-in user (a conversation of another user or organization is the same answer).</summary>
        public const string ConversationNotFound = "The conversation was not found.";

        /// <summary>The text of a conversation that was marked as a favorite.</summary>
        public const string ConversationFavoriteOn = "Added to favorites.";

        /// <summary>The text of a conversation whose favorite mark was taken away.</summary>
        public const string ConversationFavoriteOff = "Removed from favorites.";

        /// <summary>The text of a conversation that was renamed.</summary>
        public const string ConversationRenamed = "Conversation renamed.";

        /// <summary>The text of a conversation that was removed from the history.</summary>
        public const string ConversationRemoved = "Conversation removed from your history.";

        /// <summary>The text of an answer that was not found among the user's own answers.</summary>
        public const string AnswerNotFound = "The answer was not found.";

        /// <summary>The text of a thumbs rating that was saved.</summary>
        public const string FeedbackSaved = "Thanks for your feedback.";

        /// <summary>The title is blank or too long.</summary>
        public const string ConversationTitleInvalid = "Enter a title of up to 200 characters.";

        /// <summary>The rating is not 0, 1 or 2.</summary>
        public const string FeedbackRatingInvalid = "The rating is not valid.";

        /// <summary>The answer id is not valid.</summary>
        public const string AnswerIdInvalid = "The answer is not valid.";

        /// <summary>The reason is too long.</summary>
        public const string FeedbackCommentInvalid = "Enter a reason of up to 300 characters.";

        /// <summary>The message is empty.</summary>
        public const string MessageRequired = "Enter a message.";

        /// <summary>The message is too long.</summary>
        public const string MessageTooLong = "The message is too long.";

        /// <summary>The page route is not valid.</summary>
        public const string RoutePathInvalid = "The page route is not valid.";

        /// <summary>The message holds a character that is not allowed.</summary>
        public const string MessageInvalidCharacters = "The message contains characters that are not allowed.";

        /// <summary>The conversation id is not valid.</summary>
        public const string ConversationIdInvalid = "The conversation is not valid.";

        /// <summary>The model the user asked for is not positive.</summary>
        public const string ModelIdInvalid = "Select a valid model.";

        /// <summary>The model the user asked for is not one the organization may use (unknown, inactive, another provider, or outside the models staff allowed).</summary>
        public const string ModelNotAvailable = "This model is not available for your organization.";
    }

    /// <summary>
    /// Fixed service codes and staff-facing messages of the model calls (key test and test message), English only like the rest of the Acutis staff pages.
    /// </summary>
    public static class AIKeyTestMessages
    {
        /// <summary>The connection test passed.</summary>
        public const string TestPassed = "The connection test passed.";

        /// <summary>The provider refused the key.</summary>
        public const string AuthFailed = "The provider refused the key. The key is now marked Invalid.";

        /// <summary>The provider has no adapter yet.</summary>
        public const string NoAdapter = "There is no adapter for this provider yet.";

        /// <summary>The key cannot be read (the master key or the platform key setting is missing, or the key is damaged).</summary>
        public const string KeyUnavailable = "The key cannot be read. Check the master key and the platform key settings.";

        /// <summary>The address of the provider is refused by the outbound address policy.</summary>
        public const string UrlRefused = "The provider address is not allowed.";

        /// <summary>The provider did not accept the request.</summary>
        public const string BadRequest = "The provider did not accept the test request. The key status is unchanged.";

        /// <summary>The provider refused the call for this key and model (HTTP 403): no credit left, a spending limit, or no access to the model.</summary>
        public const string Forbidden = "The provider refused the call for this key and model. Check that the provider account has credit left and may use the model. The key status is unchanged.";

        /// <summary>The provider is busy or not reachable.</summary>
        public const string Unreachable = "The provider is busy or not reachable. The key status is unchanged.";

        /// <summary>The call failed for another reason.</summary>
        public const string Other = "The provider call failed. The key status is unchanged.";

        /// <summary>The provider has no active model for the key.</summary>
        public const string NoModel = "The provider has no active model for this key.";

        /// <summary>The AI customer is switched off.</summary>
        public const string AccountDisabled = "The AI customer is switched off.";

        /// <summary>The AI customer has no key.</summary>
        public const string AccountNoKey = "The AI customer has no key.";

        /// <summary>The key of the AI customer is invalid or expired.</summary>
        public const string AccountKeyInvalid = "The key of the AI customer is invalid or expired.";

        /// <summary>The token limit of the key is used up.</summary>
        public const string AccountLimitReached = "The token limit of the key is used up.";

        /// <summary>The default test message text.</summary>
        public const string DefaultTestText = "Reply with one short sentence to confirm that you are working.";

        /// <summary>The system text of a staff test message.</summary>
        public const string TestSystemText = "You are the OptionC assistant. This is a connection check from the staff. Reply in one short sentence.";

        /// <summary>The text of a connection test call.</summary>
        public const string ConnectionTestText = "ping";

        /// <summary>The test message is too long.</summary>
        public const string TestMessageTooLong = "The test message is too long.";
    }

    /// <summary>
    /// Log templates of the chat and the model calls. None holds a key, a message or a reply.
    /// </summary>
    public static class AIChatLogMessages
    {
        /// <summary>Sending a chat message failed; the argument is the user.</summary>
        public const string SendFailed = "Sending an AI chat message failed for user {UserId}.";

        /// <summary>Reading the conversations failed; the argument is the user.</summary>
        public const string ListFailed = "Reading the AI chat conversations failed for user {UserId}.";

        /// <summary>Reading one conversation failed; the arguments are the conversation and the user.</summary>
        public const string GetFailed = "Reading AI chat conversation {ConversationId} failed for user {UserId}.";

        /// <summary>Marking a conversation as a favorite failed.</summary>
        public const string FavoriteConversationFailed = "Changing the favorite mark of AI chat conversation {ConversationId} failed for user {UserId}.";

        /// <summary>Renaming a conversation failed.</summary>
        public const string RenameFailed = "Renaming AI chat conversation {ConversationId} failed for user {UserId}.";

        /// <summary>Removing a conversation from the history failed.</summary>
        public const string ArchiveFailed = "Removing AI chat conversation {ConversationId} from the history failed for user {UserId}.";

        /// <summary>Saving the thumbs of an answer failed.</summary>
        public const string FeedbackFailed = "Saving the feedback on AI chat answer {MessageId} failed for user {UserId}.";

        /// <summary>Starting a conversation failed; the argument is the user.</summary>
        public const string StartFailed = "Starting an AI chat conversation failed for user {UserId}.";

        /// <summary>Reading the models the user can pick failed; the argument is the user.</summary>
        public const string ModelListFailed = "Reading the AI chat models failed for user {UserId}.";

        /// <summary>A message was refused because the requested model is not allowed for the account; the arguments are the user and the account (the model id is a number, never text).</summary>
        public const string ModelNotAllowed = "An AI chat request for a model the account may not use was refused for user {UserId} (account {AccountId}).";

        /// <summary>The provider call failed; the arguments are the provider kind, the error kind and the user.</summary>
        public const string ProviderCallFailed = "The AI provider call failed (provider kind {ProviderKind}, error {ErrorKind}) for user {UserId}.";

        /// <summary>The provider refused the key and it was marked Invalid; the argument is the key.</summary>
        public const string KeyMarkedInvalid = "AI key {KeyId} was marked Invalid after the provider refused it.";

        /// <summary>The usage of a call could not be recorded; the arguments are the account and the user.</summary>
        public const string UsageNotRecorded = "The usage of an AI call was not recorded for account {AccountId} and user {UserId}.";

        /// <summary>A safety rule replaced an answer; the arguments are the rule code and the user.</summary>
        public const string ReplyReplaced = "A safety rule replaced an AI answer: {RuleCode} (user {UserId}).";

        /// <summary>A safety rule stopped a user message; the arguments are the rule code and the user.</summary>
        public const string MessageStopped = "A safety rule stopped an AI chat message: {RuleCode} (user {UserId}).";

        /// <summary>A refused message could not be recorded as a security event; the chat still answered with the refusal. The arguments are the rule code and the user.</summary>
        public const string SecurityEventNotRecorded = "A refused AI chat message ({RuleCode}) could not be recorded as a security event for user {UserId}.";

        /// <summary>The locked baseline rules are missing from the rules pack, so the assistant refuses to answer; the argument is the user.</summary>
        public const string BaselineMissing = "The locked baseline rules are missing from the rules pack; the AI assistant refused to answer user {UserId}.";

        /// <summary>The connection test of a key failed to run; the arguments are the key and the user.</summary>
        public const string KeyTestFailed = "The connection test of AI key {KeyId} failed for user {UserId}.";

        /// <summary>The staff test message failed to run; the arguments are the account and the user.</summary>
        public const string TestMessageFailed = "The test message for AI customer {AccountId} failed for user {UserId}.";

        /// <summary>The cleaned piece of the provider's own error text of a failed call; the arguments are the provider kind, the HTTP status and the text (server log only).</summary>
        public const string AdapterCallFailedDetail = "The provider's reply to the failed call (provider kind {ProviderKind}, HTTP {StatusCode}): {Detail}";

        /// <summary>A provider call failed; the arguments are the provider kind, the HTTP status (0 when none) and the error kind.</summary>
        public const string AdapterCallFailed = "An AI provider call failed (provider kind {ProviderKind}): HTTP {StatusCode}, error {ErrorKind}.";

        /// <summary>The provider address was refused; the argument is the provider kind.</summary>
        public const string AddressRefused = "The AI provider address was refused by the outbound address policy (provider kind {ProviderKind}).";

        /// <summary>The key of a call could not be read; the arguments are the key and the reason.</summary>
        public const string KeyNotReadable = "AI key {KeyId} could not be read for a call: {Reason}.";

        /// <summary>The reason: the key does not exist.</summary>
        public const string ReasonNotFound = "not found";

        /// <summary>The reason: the key is not Active or has expired.</summary>
        public const string ReasonNotActive = "not active or expired";

        /// <summary>The reason: the cipher text cannot be decrypted, or the master key is not set.</summary>
        public const string ReasonUnreadable = "cannot be decrypted or looked up";

        /// <summary>A user or an account reached its daily limit of model calls and the message was not sent to the provider; the arguments are the scope (user or account), the user, the account, the calls made today and the limit.</summary>
        public const string DailyLimitReached = "The daily AI chat limit was reached ({Scope}) for user {UserId} and account {AccountId}: {Calls} model calls today, limit {Limit}.";

        /// <summary>The system prompt prefix is too small to be cached, so the request carries no cache marker; logged once per process for a portal and page; the arguments are the portal, the page (or none), the estimated tokens and the minimum.</summary>
        public const string CacheSkipped = "AI prompt caching was skipped for portal {Portal} and page {Page}: the stable prefix is about {EstimatedTokens} tokens, below the minimum of {MinTokens}.";

        /// <summary>A data tool ran for a chat message. Only the tool code, the outcome, the row count and the duration are logged: never the data, an argument or a name.</summary>
        public const string DataToolRan = "AI data tool {Tool} ran for user {UserId}: outcome {Outcome}, {Rows} rows, {DurationMs} ms.";

        /// <summary>A data tool failed (a database error or the timeout); the exception is logged with the tool code and the user, never with an argument.</summary>
        public const string DataToolFailed = "AI data tool {Tool} failed for user {UserId}.";

        /// <summary>The model's reply looked like a tool request but could not be used (a tool that is not offered, a bad argument, junk, or more than one request) and nothing was run; the argument is the reason code.</summary>
        public const string DataToolRequestRejected = "An AI data tool request from the model was rejected for user {UserId}: {Reason}.";

        /// <summary>Building the navigation card of a reply failed for the user; the reply is shown without a card.</summary>
        public const string NavigationFailed = "Building the navigation card failed for user {UserId}; the reply is shown without it.";

        /// <summary>A user asked to add or change something on a page where the role has no Read/Write right and was given the access notice with no model call; the arguments are the user and the portal.</summary>
        public const string AccessNoticeGiven = "An access notice was given to user {UserId} on the {Portal} portal: the role has no Read/Write right for the requested change; no model call was made.";

        /// <summary>A user asked for a page by name and the page finder answered with the navigation card, with no model call; the arguments are the user, the portal and the number of pages on the card.</summary>
        public const string PageFinderAnswered = "The page finder answered user {UserId} on the {Portal} portal with {Pages} page(s); no model call was made.";

        /// <summary>A user pasted a table with a request to add its rows and the chat answered with one add-form card for each row, with no model call; the arguments are the user, the portal and the number of cards.</summary>
        public const string PrefillAnswered = "The table prefill answered user {UserId} on the {Portal} portal with {Cards} card(s); nothing was saved and no model call was made.";

        /// <summary>The page finder failed for the user; the message goes on to the FAQ and the model as if no page had been looked for.</summary>
        public const string PageFinderFailed = "The page finder failed for user {UserId}; the message goes on to the ordinary chat.";

        /// <summary>The related pages of a question could not be looked up; the model answers with the help of the current page only.</summary>
        public const string RelatedPagesFailed = "The related pages could not be read for user {UserId}; the model answers from the page the user is on.";

        /// <summary>A user asked how to add or change something and the fixed how-to steps answered, with no model call; the arguments are the user, the portal and the action code.</summary>
        public const string HowToAnswered = "A how-to answer was given to user {UserId} on the {Portal} portal for the action {ActionCode}; no model call was made.";

        /// <summary>The model asked for another tool after it had used every tool call it may make for one message; nothing was run.</summary>
        public const string DataToolLimitReached = "The model asked for more data tools than the limit of {Limit} per message for user {UserId}; nothing was run.";

        /// <summary>Reading the rights that decide which data tools are offered failed; the chat goes on with no tool (it fails closed).</summary>
        public const string DataToolRightsFailed = "Reading the data tool rights failed for user {UserId}; no tool is offered.";

        /// <summary>Writing the audit row of a data tool run failed; the chat goes on.</summary>
        public const string DataToolAuditFailed = "Writing the audit row of AI data tool {Tool} failed for user {UserId}.";
    }
}
