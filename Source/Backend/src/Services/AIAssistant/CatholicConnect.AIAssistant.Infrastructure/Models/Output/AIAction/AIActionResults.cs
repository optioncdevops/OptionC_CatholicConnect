namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIAction
{
    /// <summary>
    /// One proposal as the database holds it (AIAssistant.PendingAction).
    /// </summary>
    public class AIPendingActionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the conversation.</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the assistant message the proposal follows.</summary>
        public long? MessageId { get; set; }

        /// <summary>Gets or sets the portal: diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the action code.</summary>
        public string ActionCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the frozen canonical payload JSON.</summary>
        public string PayloadJson { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 of the payload text.</summary>
        public byte[] PayloadHash { get; set; } = [];

        /// <summary>Gets or sets the status: 1 pending, 2 executing, 3 executed, 4 failed, 5 rejected, 6 expired.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets when the proposal can no longer be approved.</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>Gets or sets when the proposal was created.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets when it was decided.</summary>
        public DateTime? DecidedAt { get; set; }

        /// <summary>Gets or sets the HTTP status the portal API answered.</summary>
        public int? HttpStatus { get; set; }

        /// <summary>Gets or sets the message the portal API answered.</summary>
        public string? ResultMessage { get; set; }

        /// <summary>Gets or sets the new id the portal API answered.</summary>
        public string? ResultRef { get; set; }

        /// <summary>Gets or sets a value indicating whether this call moved the row (the claim, the completion, the rejection or the creation).</summary>
        public bool Changed { get; set; }
    }

    /// <summary>
    /// The number of proposals the expire sweep closed.
    /// </summary>
    public class AIPendingActionCountResult
    {
        /// <summary>Gets or sets the count.</summary>
        public int Count { get; set; }
    }

    /// <summary>
    /// One option of a choice the assistant offers: a short label, a one-line description and whether it is the recommended one. Choosing it sends the label as the user's next message.
    /// </summary>
    public class AIChoiceOptionResult
    {
        /// <summary>Gets or sets the label of the option (plain text, at most 80 characters).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the one-line description of the option (plain text, at most 160 characters), or empty.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether this is the recommended option (at most one per choice).</summary>
        public bool Recommended { get; set; }
    }

    /// <summary>
    /// A decision the assistant asks the user to make: a question and two to four options. It is stored with the assistant message and shown under it; it is only a convenience for typing the answer, so choosing an option is an
    /// ordinary user message with every check of one.
    /// </summary>
    public class AIChoiceSetResult
    {
        /// <summary>Gets or sets the question (plain text, at most 200 characters).</summary>
        public string Question { get; set; } = string.Empty;

        /// <summary>Gets or sets the options, two to four.</summary>
        public List<AIChoiceOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// One label and value of the approval card: the final value the portal will receive, as text.
    /// </summary>
    public class AIActionCardRowResult
    {
        /// <summary>Gets or sets the label of the field (Title Case).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the value, plain text.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>
    /// The approval card the chat shows: what will change, built from the frozen payload and the catalog, and how the proposal stands.
    /// </summary>
    public class AIActionCardResult
    {
        /// <summary>Gets or sets the proposal identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the conversation.</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the assistant message the card follows, or null.</summary>
        public long? MessageId { get; set; }

        /// <summary>Gets or sets the action code.</summary>
        public string ActionCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the card.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the label and value rows.</summary>
        public List<AIActionCardRowResult> Rows { get; set; } = [];

        /// <summary>Gets or sets the status: 1 pending, 2 executing, 3 executed, 4 failed, 5 rejected, 6 expired.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets when the card can no longer be approved.</summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>Gets or sets when the proposal was created.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets the message of the portal API for an executed or failed proposal, unchanged; for a rejected or expired card the standard text.</summary>
        public string? ResultMessage { get; set; }

        /// <summary>Gets or sets the HTTP status the portal API answered, or null.</summary>
        public int? HttpStatus { get; set; }

        /// <summary>Gets or sets the new id the portal API answered, or null.</summary>
        public string? ResultRef { get; set; }

        /// <summary>Gets or sets a note about the card that is not an outcome (for example that the portal did not recognise a field); empty when none.</summary>
        public string WarningText { get; set; } = string.Empty;
    }

    /// <summary>
    /// One field of an in-chat form: what the form needs to draw the control and check the value before it is sent (the server checks again).
    /// </summary>
    public class AIActionFormFieldResult
    {
        /// <summary>Gets or sets the name of the field (the key of the value that is sent back).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the label (Title Case).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind: 1 text, 2 number, 3 flag, 4 date, 5 choice.</summary>
        public int Type { get; set; }

        /// <summary>Gets or sets a value indicating whether the field must be filled in.</summary>
        public bool Required { get; set; }

        /// <summary>Gets or sets the longest text (text fields), or 0.</summary>
        public int MaxLength { get; set; }

        /// <summary>Gets or sets a value indicating whether the text may have several lines.</summary>
        public bool MultiLine { get; set; }

        /// <summary>Gets or sets the format hint of a text with a pattern (for example "(999) 999-9999"), or null.</summary>
        public string? PatternHint { get; set; }

        /// <summary>Gets or sets the lowest number (number fields).</summary>
        public int Min { get; set; }

        /// <summary>Gets or sets the highest number (number fields).</summary>
        public int Max { get; set; }

        /// <summary>Gets or sets a value indicating whether a date may not be later than today.</summary>
        public bool NotInFuture { get; set; }

        /// <summary>Gets or sets the labels of a choice field, in order; the label is what is sent back.</summary>
        public List<string> Options { get; set; } = [];

        /// <summary>Gets or sets the word for true in a flag field.</summary>
        public string TrueLabel { get; set; } = string.Empty;

        /// <summary>Gets or sets the word for false in a flag field.</summary>
        public string FalseLabel { get; set; } = string.Empty;

        /// <summary>Gets or sets the value the field starts with (canonical text), or null.</summary>
        public string? DefaultValue { get; set; }
    }

    /// <summary>
    /// One form the user's role may fill in.
    /// </summary>
    public class AIActionFormResult
    {
        /// <summary>Gets or sets the action code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the title (Title Case), for example "New Announcement".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the portal page where the same change is made by hand.</summary>
        public string PageTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the fields in order.</summary>
        public List<AIActionFormFieldResult> Fields { get; set; } = [];
    }

    /// <summary>
    /// A form the user's role may not fill in, so the chat can tell the user to ask for access.
    /// </summary>
    public class AIActionFormBlockedResult
    {
        /// <summary>Gets or sets the action code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the title (Title Case).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the portal page the role has no Read/Write right on.</summary>
        public string PageTitle { get; set; } = string.Empty;
    }

    /// <summary>
    /// The forms of the signed-in user: the ones the role may fill in and the ones it may not.
    /// </summary>
    public class AIActionFormListResult
    {
        /// <summary>Gets or sets the forms the role may fill in.</summary>
        public List<AIActionFormResult> Forms { get; set; } = [];

        /// <summary>Gets or sets the forms the role may not fill in.</summary>
        public List<AIActionFormBlockedResult> NotAllowed { get; set; } = [];

        /// <summary>Gets or sets the notice that says whom to ask for access, in the user's language; empty when nothing is blocked.</summary>
        public string AccessNotice { get; set; } = string.Empty;
    }

    /// <summary>
    /// One value of a form that cannot be used: the field and a sentence for the user. A form-level problem has an empty field.
    /// </summary>
    public class AIActionFieldErrorResult
    {
        /// <summary>Gets or sets the field name, or empty for a problem of the whole form.</summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the message.</summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer to a prepared form: either field errors (no card) or the conversation, the two messages and the approval card.
    /// </summary>
    public class AIActionPrepareResult
    {
        /// <summary>Gets or sets the conversation the card was added to (0 when the form was not accepted).</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the message the user's form is recorded as in the conversation, empty when not accepted.</summary>
        public string UserText { get; set; } = string.Empty;

        /// <summary>Gets or sets the assistant's standard answer that goes with the card, empty when not accepted.</summary>
        public string Reply { get; set; } = string.Empty;

        /// <summary>Gets or sets the approval card, or null when the form was not accepted.</summary>
        public AIActionCardResult? Card { get; set; }

        /// <summary>Gets or sets the values that cannot be used; empty when the form was accepted.</summary>
        public List<AIActionFieldErrorResult> Errors { get; set; } = [];
    }
}
