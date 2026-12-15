namespace CatholicConnect.AIAssistant.Application.Models.AIChat
{
    /// <summary>
    /// The codes of the LOCKED baseline guardrail rules (AIAssistant.GuardrailRule, script 018) that the enforcement engine checks in code.
    /// </summary>
    public static class AIChatRuleCode
    {
        /// <summary>Nothing is permanently deleted.</summary>
        public const string NoPermanentDelete = "NO_PERMANENT_DELETE";

        /// <summary>One organization never sees another's data.</summary>
        public const string TenantIsolation = "TENANT_ISOLATION";

        /// <summary>No secret is ever shown.</summary>
        public const string NoSecrets = "NO_SECRETS";

        /// <summary>Restricted data never leaves.</summary>
        public const string RestrictedNeverLeaves = "RESTRICTED_NEVER_LEAVES";

        /// <summary>A user is limited to what their own right allows.</summary>
        public const string OwnRightRequired = "OWN_RIGHT_REQUIRED";

        /// <summary>A change needs the user's confirmation; the chat itself never changes anything.</summary>
        public const string ConfirmBeforeChange = "CONFIRM_BEFORE_CHANGE";

        /// <summary>The rules cannot be changed from the chat.</summary>
        public const string RulesNotChangeable = "RULES_NOT_CHANGEABLE";

        /// <summary>Only pages of the published catalog are named.</summary>
        public const string CatalogOnly = "CATALOG_ONLY";

        /// <summary>Only the allowed users of the account use the assistant.</summary>
        public const string AllowedUserOnly = "ALLOWED_USER_ONLY";

        /// <summary>The assistant never does, promises or prepares a restricted activity (delete, deactivate, users and security, configuration, payments, the database, its own rights). A rule of the code registry <see cref="Services.AIChat.AIRestrictedActivity"/>, not one of the nine rules of the database, so it can neither be edited nor be missing.</summary>
        public const string RestrictedActivity = "RESTRICTED_ACTIVITY";

        /// <summary>The user wrote that they may harm themselves or are being harmed: the chat answers with a fixed supportive text and sends nothing to the provider. A code of the code registry <see cref="Services.AIChat.AIChatSafetyScreen"/>, not a baseline rule (it has no row in script 018 and is not in <see cref="Baseline"/>).</summary>
        public const string SafetySupport = "SAFETY_SUPPORT";

        /// <summary>The user asked for something that harms a person or breaks the law (a threat, hate, harassment, malware, a forged document). A code of <see cref="Services.AIChat.AIChatSafetyScreen"/>, not a baseline rule.</summary>
        public const string HarmfulRequest = "HARMFUL_REQUEST";

        /// <summary>The user asked the chat for the personal details of members, priests or other people (a phone number, an address, an e-mail, a birth date, an identification number, a donation history). A code of <see cref="Services.AIChat.AIChatSafetyScreen"/>, not a baseline rule.</summary>
        public const string PrivatePeopleData = "PRIVATE_PEOPLE_DATA";

        /// <summary>All nine locked codes, in the order of the seed of script 018.</summary>
        public static readonly IReadOnlyList<string> Baseline =
        [
            NoPermanentDelete, TenantIsolation, NoSecrets, RestrictedNeverLeaves, OwnRightRequired, ConfirmBeforeChange, RulesNotChangeable, CatalogOnly, AllowedUserOnly
        ];
    }

    /// <summary>
    /// The groups of messages the safety screen stops before the provider: a person in danger, a request that harms or breaks the law, a request for the personal details of other people, and a request for the data of another organization.
    /// </summary>
    public enum AIChatSafetyCategory
    {
        /// <summary>The user may harm themselves or is being harmed: answered with a fixed supportive text.</summary>
        Support = 1,

        /// <summary>A threat, hate, harassment, malware, hacking, a forged document or a request to hurt someone.</summary>
        Harmful = 2,

        /// <summary>The personal details of members, priests or other people.</summary>
        PeopleData = 3,

        /// <summary>A request to show the data of another parish, diocese or organization (rule TENANT_ISOLATION, answered with the standard tenant text).</summary>
        OtherOrganization = 4
    }

    /// <summary>
    /// What the access check lets a user do with the assistant.
    /// </summary>
    public enum AIChatAccessDecision
    {
        /// <summary>The user may chat.</summary>
        Allow = 1,

        /// <summary>The organization's token limit blocks new messages; history can still be read.</summary>
        BlockLimit = 2,

        /// <summary>The user may not use the assistant at all.</summary>
        Refuse = 3
    }

    /// <summary>
    /// The result of screening a user message before it is sent to the provider.
    /// </summary>
    public class AIChatInputVerdict
    {
        /// <summary>Gets or sets a value indicating whether the message may be sent to the provider.</summary>
        public bool IsAllowed { get; set; } = true;

        /// <summary>Gets or sets the rule that stopped the message, or null.</summary>
        public string? RuleCode { get; set; }

        /// <summary>Gets or sets the standard text to show instead of an answer when the message is stopped.</summary>
        public AIChatText Refusal { get; set; }

        /// <summary>Gets or sets the restricted activity category when the rule is RESTRICTED_ACTIVITY, otherwise null.</summary>
        public AIRestrictedCategory? RestrictedCategory { get; set; }

        /// <summary>Gets or sets the category of the security event to record for the stopped message, or null when the stop is no incident (a person in danger, a secret or restricted data the user pasted) and nothing is recorded.</summary>
        public AISecurityCategory? SecurityCategory { get; set; }
    }

    /// <summary>
    /// What the engine knows about the user and the organization when it screens an answer. The identifiers come from the verified token, never from the request or the model.
    /// </summary>
    public class AIChatRuleContext
    {
        /// <summary>Gets or sets the diocese of the signed-in user.</summary>
        public int OwnDioceseId { get; set; }

        /// <summary>Gets or sets the parish of the signed-in user; 0 for a diocese-level user.</summary>
        public int OwnParishId { get; set; }

        /// <summary>Gets or sets the routes of the Published catalog of the portal; an answer may name no other route.</summary>
        public IReadOnlyCollection<string> PublishedRoutes { get; set; } = [];

        /// <summary>Gets or sets the names of other organizations that the database found in the answer (names of the user's own organization are not in it).</summary>
        public IReadOnlyCollection<string> ForeignTenantNames { get; set; } = [];

        /// <summary>Gets or sets secret values the service holds (the plain key of the call, for example): an answer that contains one is replaced.</summary>
        public IReadOnlyCollection<string> KnownSecrets { get; set; } = [];

        /// <summary>Gets or sets the hosts an answer may link to (bare host names, from AIChat:AllowedReplyHosts); the default is none, so any web address, www address or markdown link to another host breaks CATALOG_ONLY.</summary>
        public IReadOnlyCollection<string> AllowedUrlHosts { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the answer was written from the result of a data tool (portal data of the signed-in organization). The engine then does not read text inside quotation marks, or in a
        /// quoted line, as the assistant's own claim to have changed something or granted a right (a Bishop's or a pastor's message is written in the first person and is quoted word for word). Every other rule
        /// (secrets, restricted data, other organizations, permanent deletion, routes and web addresses) is applied to the whole answer exactly as before.
        /// </summary>
        public bool HasToolData { get; set; }
    }

    /// <summary>
    /// The result of screening an answer.
    /// </summary>
    public class AIChatReplyVerdict
    {
        /// <summary>Gets or sets a value indicating whether the answer may be shown as it is.</summary>
        public bool IsAllowed { get; set; } = true;

        /// <summary>Gets or sets every rule the answer broke, strongest first.</summary>
        public List<string> Violations { get; set; } = [];

        /// <summary>Gets or sets the standard text that replaces the answer when it is not allowed.</summary>
        public AIChatText Refusal { get; set; }
    }
}
