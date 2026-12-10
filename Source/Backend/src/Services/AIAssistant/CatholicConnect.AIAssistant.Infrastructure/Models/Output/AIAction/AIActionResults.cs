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
}
