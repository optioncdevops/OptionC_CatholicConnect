namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The texts of the chat for the proposed changes, by meaning. The wording is in <see cref="AIActionTexts"/>, one English and one Spanish text per meaning (the Spanish is a first draft for a native speaker to review).
    /// </summary>
    public enum AIActionText
    {
        /// <summary>The chat answer that goes with a new approval card: the change is prepared and waits for the user.</summary>
        Prepared = 1,

        /// <summary>The model could not give a usable request after being sent back for the missing or wrong values.</summary>
        ProposalFailed = 2,

        /// <summary>The start of the message that records an approved and saved change; the message of the portal API follows unchanged.</summary>
        ApprovedLead = 3,

        /// <summary>The start of the message that records an approved change the portal did not accept; the message of the portal API follows unchanged.</summary>
        FailedLead = 4,

        /// <summary>The message that records a rejected change.</summary>
        Rejected = 5,

        /// <summary>The message that records a change that was not approved in time.</summary>
        Expired = 6,

        /// <summary>The people or the record the change needs could not be read from the portal (or cannot be sent back unchanged): nothing was prepared.</summary>
        ResolveFailed = 7,

        /// <summary>The user asked to add or change something on a page where the role has no Read/Write right: nothing was started and the text says whom to ask for access. {pages} and {who} are filled in.</summary>
        AccessDenied = 8,

        /// <summary>The message that records a form the user filled in; {title} is the title of the form.</summary>
        FormFilled = 9,

        /// <summary>The start of the message that records an approved change whose result is NOT confirmed (the portal gave no answer, or a server error): it may or may not have been saved, so the user must check the page before asking again.</summary>
        UnconfirmedLead = 10,

        /// <summary>The chat answer that goes with an in-chat form the portal opens for a change the user asked for (the user fills the boxes instead of typing the values); {title} is the title of the form.</summary>
        FormOpened = 11
    }

    /// <summary>
    /// The English and Spanish wording of <see cref="AIActionText"/>, and its lookup.
    /// </summary>
    public static class AIActionTexts
    {
        /// <summary>English: the change is prepared.</summary>
        public const string PreparedEn = "I prepared this change for you. It is waiting for your approval: check the details on the card, then choose \"Approve\" or \"Reject\". Nothing is saved until you approve.";

        /// <summary>Spanish: the change is prepared.</summary>
        public const string PreparedEs = "Preparé este cambio para usted. Está esperando su aprobación: revise los datos de la tarjeta y elija \"Approve\" o \"Reject\". No se guarda nada hasta que usted apruebe.";

        /// <summary>English: the request could not be prepared.</summary>
        public const string ProposalFailedEn = "I could not prepare that change. Please tell me the details again, or make the change on its page in the portal.";

        /// <summary>Spanish: the request could not be prepared.</summary>
        public const string ProposalFailedEs = "No pude preparar ese cambio. Indíqueme los datos de nuevo o haga el cambio en su página del portal.";

        /// <summary>English: the start of the record of a saved change.</summary>
        public const string ApprovedLeadEn = "Approved - saved: ";

        /// <summary>Spanish: the start of the record of a saved change.</summary>
        public const string ApprovedLeadEs = "Aprobado - guardado: ";

        /// <summary>English: the start of the record of a change the portal refused.</summary>
        public const string FailedLeadEn = "Approved, but it was not saved: ";

        /// <summary>Spanish: the start of the record of a change the portal refused.</summary>
        public const string FailedLeadEs = "Aprobado, pero no se guardó: ";

        /// <summary>English: the start of the record of a change whose result is not confirmed.</summary>
        public const string UnconfirmedLeadEn = "Approved, but the result is not confirmed: ";

        /// <summary>Spanish: the start of the record of a change whose result is not confirmed.</summary>
        public const string UnconfirmedLeadEs = "Aprobado, pero el resultado no está confirmado: ";

        /// <summary>English: the record of a rejected change.</summary>
        public const string RejectedEn = "Rejected. Nothing was saved.";

        /// <summary>Spanish: the record of a rejected change.</summary>
        public const string RejectedEs = "Rechazado. No se guardó nada.";

        /// <summary>English: the record of an expired change.</summary>
        public const string ExpiredEn = "This change expired before it was approved. Nothing was saved. Ask me again if you still want it.";

        /// <summary>Spanish: the record of an expired change.</summary>
        public const string ExpiredEs = "Este cambio venció antes de ser aprobado. No se guardó nada. Pídamelo de nuevo si aún lo desea.";

        /// <summary>English: the people or the record could not be read from the portal.</summary>
        public const string ResolveFailedEn = "I could not read the people or the record I need from the portal just now, so I did not prepare anything. Please try again in a moment, or make the change on its page in the portal.";

        /// <summary>Spanish: the people or the record could not be read from the portal.</summary>
        public const string ResolveFailedEs = "No pude leer del portal las personas o el registro que necesito, así que no preparé nada. Inténtelo de nuevo en un momento o haga el cambio en su página del portal.";

        /// <summary>English: the role has no Read/Write right on the page of the change. {pages} is the page name(s) and {who} the person to ask.</summary>
        public const string AccessDeniedEn = "You do not have permission to add or change records on {pages}. Your role does not have Read/Write access to it, so I did not start this change. To get access, ask your {who} to give your role Read/Write access to {pages}, then ask me again.";

        /// <summary>Spanish: the role has no Read/Write right on the page of the change. {pages} is the page name(s) and {who} the person to ask.</summary>
        public const string AccessDeniedEs = "Usted no tiene permiso para agregar o cambiar registros en {pages}. Su rol no tiene acceso de lectura y escritura a esa página, así que no inicié este cambio. Para obtener acceso, pida a su {who} que otorgue a su rol acceso de lectura y escritura a {pages} y vuelva a preguntarme.";

        /// <summary>English: the record of a form the user filled in. {title} is the title of the form.</summary>
        public const string FormFilledEn = "I filled in the form: {title}.";

        /// <summary>Spanish: the record of a form the user filled in. {title} is the title of the form.</summary>
        public const string FormFilledEs = "Llené el formulario: {title}.";

        /// <summary>English: the form is open. {title} is the title of the form.</summary>
        public const string FormOpenedEn = "Fill in the form below to prepare **{title}**. Each box is one field; required fields are marked. I will prepare it for your approval: nothing is saved until you approve it.";

        /// <summary>Spanish: the form is open. {title} is the title of the form.</summary>
        public const string FormOpenedEs = "Complete el formulario de abajo para preparar **{title}**. Cada casilla es un campo; los obligatorios están marcados. Lo prepararé para su aprobación: no se guarda nada hasta que usted apruebe.";

        /// <summary>English: the person to ask for access on the Diocese portal.</summary>
        public const string DioceseAdministratorEn = "Diocese administrator";

        /// <summary>English: the person to ask for access on the Parish portal.</summary>
        public const string ParishAdministratorEn = "Parish administrator";

        /// <summary>Spanish: the person to ask for access on the Diocese portal.</summary>
        public const string DioceseAdministratorEs = "administrador de la diócesis";

        /// <summary>Spanish: the person to ask for access on the Parish portal.</summary>
        public const string ParishAdministratorEs = "administrador de la parroquia";

        /// <summary>
        /// Returns the text of one meaning in the language of the chat.
        /// </summary>
        /// <param name="text">The meaning.</param>
        /// <param name="language">The language: en or es (anything else is English).</param>
        /// <returns>The text.</returns>
        public static string Get(AIActionText text, string language)
        {
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            return text switch
            {
                AIActionText.Prepared => spanish ? PreparedEs : PreparedEn,
                AIActionText.ProposalFailed => spanish ? ProposalFailedEs : ProposalFailedEn,
                AIActionText.ApprovedLead => spanish ? ApprovedLeadEs : ApprovedLeadEn,
                AIActionText.FailedLead => spanish ? FailedLeadEs : FailedLeadEn,
                AIActionText.UnconfirmedLead => spanish ? UnconfirmedLeadEs : UnconfirmedLeadEn,
                AIActionText.Rejected => spanish ? RejectedEs : RejectedEn,
                AIActionText.Expired => spanish ? ExpiredEs : ExpiredEn,
                AIActionText.ResolveFailed => spanish ? ResolveFailedEs : ResolveFailedEn,
                AIActionText.AccessDenied => spanish ? AccessDeniedEs : AccessDeniedEn,
                AIActionText.FormFilled => spanish ? FormFilledEs : FormFilledEn,
                AIActionText.FormOpened => spanish ? FormOpenedEs : FormOpenedEn,
                _ => spanish ? ProposalFailedEs : ProposalFailedEn
            };
        }
    }

    /// <summary>
    /// User-facing messages of the approve and reject actions returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages. A message of the portal API is never changed: it is shown as the API wrote it.
    /// </summary>
    public static class AIActionMessages
    {
        /// <summary>The proposal is not the user's, does not exist, or belongs to another portal or account.</summary>
        public const string NotFound = "This change was not found.";

        /// <summary>The actions are switched off, or the portal API address is not configured.</summary>
        public const string NotAvailable = "Changes through the assistant are not available right now.";

        /// <summary>The proposal was already claimed and is being sent (a second click or tab).</summary>
        public const string AlreadyRunning = "This change is already being saved.";

        /// <summary>The proposal was rejected.</summary>
        public const string Rejected = "The change was rejected. Nothing was saved.";

        /// <summary>The proposal was not approved in time.</summary>
        public const string Expired = "This change expired before it was approved. Nothing was saved.";

        /// <summary>The proposal was already decided and cannot be decided again.</summary>
        public const string NotPending = "This change was already decided.";

        /// <summary>The stored payload no longer matches the hash taken when it was frozen, or no longer passes the catalog: nothing is sent.</summary>
        public const string PayloadChanged = "The prepared change no longer matches what was approved, so it was not sent.";

        /// <summary>The record was changed by somebody else after the card was made (or could not be read again): nothing is sent, so a stale card never overwrites or reverts it.</summary>
        public const string RecordChanged = "This item was changed after the change was prepared, so nothing was saved. Please ask for the change again.";

        /// <summary>The portal gave no usable answer: the change may or may not have been saved, and it is never sent again.</summary>
        public const string NotSent = "The portal could not be reached, so it is not known whether the change was saved. Check the page before you try again.";

        /// <summary>The portal refused the change and gave no message.</summary>
        public const string PortalRefused = "The portal refused the change.";

        /// <summary>The portal accepted the change and gave no message.</summary>
        public const string PortalSaved = "Saved successfully.";

        /// <summary>The proposal identifier is missing or not positive.</summary>
        public const string ActionIdRequired = "A change is required.";

        /// <summary>The form does not exist, or has no in-chat form.</summary>
        public const string FormNotFound = "This form was not found.";

        /// <summary>The form has values that cannot be used (the values are returned against their fields).</summary>
        public const string FormInvalid = "Please correct the highlighted fields.";

        /// <summary>The form was accepted and an approval card was stored.</summary>
        public const string FormPrepared = "The change is prepared and waits for your approval.";

        /// <summary>The action code of a form is missing or longer than an action code.</summary>
        public const string FormActionRequired = "A form is required.";

        /// <summary>The form sends too many values, or a value that is too long.</summary>
        public const string FormValuesInvalid = "The form values are not valid.";

        /// <summary>A form field is required and was left empty.</summary>
        public const string FieldRequired = "This field is required.";
    }

    /// <summary>
    /// Log templates of the actions. A log line holds ids, the action code, the status and the duration; never a field value, a token or a message of the user.
    /// </summary>
    public static class AIActionLogMessages
    {
        /// <summary>Reading the offered actions failed; the argument is the user.</summary>
        public const string RightsFailed = "Reading the write rights for the AI actions failed for user {UserId}.";

        /// <summary>A proposal was stored; the arguments are the proposal, the action code, the user and the portal.</summary>
        public const string ProposalCreated = "AI action proposal {ProposalId} ({ActionCode}) was prepared for user {UserId} on portal {Portal}.";

        /// <summary>Storing a proposal failed; the arguments are the action code and the user.</summary>
        public const string ProposalFailed = "Storing the AI action proposal {ActionCode} failed for user {UserId}.";

        /// <summary>The model's request was refused; the arguments are the user and the reason code.</summary>
        public const string RequestRejected = "An AI action request of user {UserId} was refused ({Reason}).";

        /// <summary>An approval was claimed; the arguments are the proposal, the action code and the user.</summary>
        public const string ApprovalClaimed = "AI action proposal {ProposalId} ({ActionCode}) was approved by user {UserId} and is being sent.";

        /// <summary>An approval did not execute because the proposal was not Pending; the arguments are the proposal, the status and the user.</summary>
        public const string ApprovalNotExecuted = "AI action proposal {ProposalId} was not executed for user {UserId}: its status is {Status}.";

        /// <summary>The outcome of an approved change; the arguments are the proposal, the action code, the status, the HTTP status and the duration.</summary>
        public const string ActionExecuted = "AI action proposal {ProposalId} ({ActionCode}) ended with status {Status}, portal answer {HttpStatus}, in {DurationMs} ms.";

        /// <summary>The stored payload failed its hash or catalog check; the arguments are the proposal and the user.</summary>
        public const string PayloadMismatch = "AI action proposal {ProposalId} was not sent for user {UserId}: the payload no longer matches its hash or the catalog.";

        /// <summary>Log text: the record of a composed change was changed after the card was made.</summary>
        public const string RecordChanged = "AI action proposal {ProposalId} was not sent for user {UserId}: the record changed after the card was made or could not be read again.";

        /// <summary>The portal API gave no usable answer to an approved change; the argument is the portal.</summary>
        public const string PortalNoAnswer = "The portal API ({Portal}) gave no usable answer to an AI action call.";

        /// <summary>Calling the portal API failed with no answer; the arguments are the proposal and the user.</summary>
        public const string PortalCallFailed = "The portal API did not answer for AI action proposal {ProposalId} of user {UserId}.";

        /// <summary>The request carried no bearer token to forward; the arguments are the proposal and the user.</summary>
        public const string TokenMissing = "AI action proposal {ProposalId} could not be sent for user {UserId}: no bearer token on the request.";

        /// <summary>Approving a proposal failed; the arguments are the proposal and the user.</summary>
        public const string ApproveFailed = "Approving AI action proposal {ProposalId} failed for user {UserId}.";

        /// <summary>Rejecting a proposal failed; the arguments are the proposal and the user.</summary>
        public const string RejectFailed = "Rejecting AI action proposal {ProposalId} failed for user {UserId}.";

        /// <summary>Reading the cards of a conversation failed; the arguments are the conversation and the user.</summary>
        public const string CardsFailed = "Reading the AI action cards of conversation {ConversationId} failed for user {UserId}.";

        /// <summary>A read of the portal at proposal time was refused or gave no usable answer; the arguments are the action code, the user, the read (list, detail, options) and the HTTP status.</summary>
        public const string ResolveReadFailed = "AI action {ActionCode} of user {UserId}: the portal read '{Read}' gave no usable answer (status {HttpStatus}).";

        /// <summary>The values of a record could not be sent back exactly as the portal holds them; the arguments are the action code and the user.</summary>
        public const string ResolveNotExact = "AI action {ActionCode} of user {UserId} was not prepared: the record's values cannot be sent back unchanged.";

        /// <summary>Resolving the people of a proposal failed; the arguments are the action code and the user.</summary>
        public const string ResolveFailed = "Resolving the people of AI action {ActionCode} failed for user {UserId}.";

        /// <summary>Reading the in-chat forms failed; the argument is the user.</summary>
        public const string FormListFailed = "Reading the AI action forms failed for user {UserId}.";

        /// <summary>Preparing a form failed; the arguments are the action code and the user.</summary>
        public const string PrepareFailed = "Preparing the AI action form {ActionCode} failed for user {UserId}.";

        /// <summary>The values of a form were refused by the rule engine; the arguments are the rule code and the user.</summary>
        public const string FormRefused = "An AI action form was refused by rule {RuleCode} for user {UserId}.";

        /// <summary>Recording the outcome message in the conversation failed; the arguments are the proposal and the user.</summary>
        public const string OutcomeMessageFailed = "Recording the outcome of AI action proposal {ProposalId} in the conversation failed for user {UserId}.";
    }
}
