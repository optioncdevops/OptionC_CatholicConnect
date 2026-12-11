namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIAction
{
    /// <summary>
    /// Limits of the proposed changes of the chat; the sizes equal the columns of AIAssistant.PendingAction.
    /// </summary>
    public static class AIActionLimits
    {
        /// <summary>Maximum length of an action code.</summary>
        public const int ActionCodeMaxLength = 60;

        /// <summary>Maximum length of the title of a proposal.</summary>
        public const int TitleMaxLength = 200;

        /// <summary>Maximum length of the message of the portal API kept with the outcome.</summary>
        public const int ResultMessageMaxLength = 500;

        /// <summary>Maximum length of the new id kept with the outcome.</summary>
        public const int ResultRefMaxLength = 100;

        /// <summary>Maximum length of the portal code.</summary>
        public const int PortalCodeMaxLength = 10;

        /// <summary>Maximum length of the comma list of feature ids.</summary>
        public const int FeatureIdsMaxLength = 200;

        /// <summary>Length of the SHA-256 payload hash in bytes.</summary>
        public const int PayloadHashLength = 32;

        /// <summary>The status of a proposal that waits for the user.</summary>
        public const int StatusPending = 1;

        /// <summary>The status of a proposal claimed by one approval and being sent to the portal API.</summary>
        public const int StatusExecuting = 2;

        /// <summary>The status of a proposal the portal API accepted.</summary>
        public const int StatusExecuted = 3;

        /// <summary>The status of a proposal the portal API refused or that could not be sent.</summary>
        public const int StatusFailed = 4;

        /// <summary>The status of a proposal the user rejected.</summary>
        public const int StatusRejected = 5;

        /// <summary>The status of a proposal not approved in time (or replaced by a newer one).</summary>
        public const int StatusExpired = 6;

        /// <summary>Most values one in-chat form may send (the largest action has far fewer fields).</summary>
        public const int FormValuesMaxCount = 30;

        /// <summary>Longest value of one in-chat form field (the longest field of the catalog is 4000 characters; the action checks its own limit).</summary>
        public const int FormValueMaxLength = 4000;
    }

    /// <summary>
    /// Body of the prepare action: the form the user filled in.
    /// </summary>
    public class AIChatActionPrepareDTO
    {
        /// <summary>Gets or sets the conversation the card is added to; null or 0 starts a new one.</summary>
        public long? ConversationId { get; set; }

        /// <summary>Gets or sets the code of the action the form belongs to.</summary>
        public string ActionCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the values by field name, as text (a date as yyyy-MM-dd, a flag as true or false, a choice as its label).</summary>
        public Dictionary<string, string?> Values { get; set; } = [];
    }

    /// <summary>
    /// Body of the approve and reject actions: the proposal the user decides.
    /// </summary>
    public class AIChatActionKeyDTO
    {
        /// <summary>Gets or sets the proposal identifier.</summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// The owner of a proposal: the account and the user of the token (never of the request).
    /// </summary>
    public class AIPendingActionOwnerDTO
    {
        /// <summary>Gets or sets the AI account.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the signed-in user.</summary>
        public int UserId { get; set; }
    }

    /// <summary>
    /// One proposal of an owner (get, reject and complete read it by id).
    /// </summary>
    public class AIPendingActionKeyDTO: AIPendingActionOwnerDTO
    {
        /// <summary>Gets or sets the proposal identifier.</summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// The approve claim: a proposal of an owner on a portal.
    /// </summary>
    public class AIPendingActionClaimDTO: AIPendingActionKeyDTO
    {
        /// <summary>Gets or sets the portal of the token: diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// The conversation whose proposals are listed.
    /// </summary>
    public class AIPendingActionListDTO: AIPendingActionOwnerDTO
    {
        /// <summary>Gets or sets the conversation.</summary>
        public long ConversationId { get; set; }
    }

    /// <summary>
    /// A new proposal: the frozen payload and who may decide it.
    /// </summary>
    public class AIPendingActionCreateDTO: AIPendingActionListDTO
    {
        /// <summary>Gets or sets the assistant message the proposal follows, or null.</summary>
        public long? MessageId { get; set; }

        /// <summary>Gets or sets the portal of the token: diocese or parish.</summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the action code.</summary>
        public string ActionCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the proposal.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the canonical payload JSON.</summary>
        public string PayloadJson { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 of the payload text.</summary>
        public byte[] PayloadHash { get; set; } = [];

        /// <summary>Gets or sets the minutes the proposal can be approved.</summary>
        public int Minutes { get; set; }
    }

    /// <summary>
    /// The outcome of an executed proposal.
    /// </summary>
    public class AIPendingActionCompleteDTO: AIPendingActionKeyDTO
    {
        /// <summary>Gets or sets the final status: executed or failed.</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the HTTP status the portal API answered, or null when it did not answer.</summary>
        public int? HttpStatus { get; set; }

        /// <summary>Gets or sets the message of the portal API (or the standard failure text).</summary>
        public string? ResultMessage { get; set; }

        /// <summary>Gets or sets the new id the portal API answered, or null.</summary>
        public string? ResultRef { get; set; }
    }

    /// <summary>
    /// The write-right read: the features, of a comma list, the user's role may change.
    /// </summary>
    public class AIActionRightsDTO: AIDataToolRightsDTO
    {
    }
}
