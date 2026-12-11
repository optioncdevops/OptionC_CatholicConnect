namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIRule
{
    /// <summary>
    /// Query DTO of the guardrail rule list. Bound from the query string of AIRuleController.GetAIRuleList. The search text is a prefix of the rule code. Sort columns: Code, Category and
    /// Effect; with no sort the locked rules come first, then by code.
    /// </summary>
    public class AIRuleQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the category filter; null for all.
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// Gets or sets the effect filter; null for all.
        /// </summary>
        public string? Effect { get; set; }

        /// <summary>
        /// Gets or sets the subject filter; null for all.
        /// </summary>
        public string? Subject { get; set; }

        /// <summary>
        /// Gets or sets the portal filter (the rules of one portal); null for all.
        /// </summary>
        public string? PortalScope { get; set; }

        /// <summary>
        /// Gets or sets the active filter; null for all.
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>
        /// Gets or sets the locked filter: true lists only the baseline rules, false only the staff rules; null for all.
        /// </summary>
        public bool? IsLocked { get; set; }
    }

    /// <summary>
    /// Query DTO of the history of one rule. Bound from the query string of AIRuleController.GetAIRuleHistoryList. Newest first; the paging columns of PagedQueryDTO apply, the search and sort
    /// columns are not used.
    /// </summary>
    public class AIRuleHistoryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the rule whose history is read.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query DTO of the rules pack preview. Bound from the query string of AIRuleController.GetAIRulesPack.
    /// </summary>
    public class AIRulesPackQueryDTO
    {
        /// <summary>
        /// Gets or sets the portal whose pack is rendered (its rules and the rules of every portal); null renders every active rule.
        /// </summary>
        public string? PortalScope { get; set; }
    }

    /// <summary>
    /// The identifier of one rule. Bound from the query string of AIRuleController.GetAIRuleById.
    /// </summary>
    public class AIRuleIdDTO
    {
        /// <summary>
        /// Gets or sets the rule identifier.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The columns every staff rule input names (add and update): what the rule is about, its effect, its qualifiers and its texts. Phase 1 has GLOBAL rules only: a rule is scoped to a portal
    /// at most, never to one customer, so there is no account, diocese or parish column here. The audit columns and the locked flag are not part of any input.
    /// </summary>
    public class AIRuleBaseDTO
    {
        /// <summary>
        /// Gets or sets the category: DataIsolation, Destructive, Privacy, Secrets, Rights, Confirmation, Scope or Tone.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the effect: Deny, RequireConfirmation, Mask, Refuse or Advise.
        /// </summary>
        public string Effect { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what the rule is about: Action, Data, Tenant, Secret, Config, Catalog, Account, Style or Topic.
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the portal the rule applies to (diocese, parish, ...); null applies it to every portal.
        /// </summary>
        public string? PortalScope { get; set; }

        /// <summary>
        /// Gets or sets the catalog verb the rule applies to (read, create, update, delete, approve, other); null for any.
        /// </summary>
        public string? AppliesToVerb { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule applies to any verb that changes data.
        /// </summary>
        public bool AppliesToChange { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule applies only to a destructive catalog action.
        /// </summary>
        public bool AppliesToDestructive { get; set; }

        /// <summary>
        /// Gets or sets the lowest field sensitivity (0 to 3) the rule applies to; null for any.
        /// </summary>
        public int? MinSensitivity { get; set; }

        /// <summary>
        /// Gets or sets the short imperative line the model reads.
        /// </summary>
        public string InstructionEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the English text shown to the user when the rule stops a step; required unless the effect is Mask or Advise.
        /// </summary>
        public string? MessageEn { get; set; }

        /// <summary>
        /// Gets or sets the Spanish text shown to the user when the rule stops a step; optional (a first draft for the native reviewer).
        /// </summary>
        public string? MessageEs { get; set; }
    }

    /// <summary>
    /// Input DTO to add a staff rule. Bound from the JSON body of AIRuleController.SaveAIRule. A rule added here is never locked; it starts active unless IsActive is false.
    /// </summary>
    public class AIRuleDTO: AIRuleBaseDTO
    {
        /// <summary>
        /// Gets or sets the rule code: capital letters, digits and the underscore. It never changes once saved.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the rule starts active.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to change a staff rule: the rule identifier and the full set of editable values. The code and the active flag are not editable here (the status has its own action). A locked
    /// rule is refused and the attempt is recorded.
    /// </summary>
    public class AIRuleUpdateDTO: AIRuleBaseDTO
    {
        /// <summary>
        /// Gets or sets the rule identifier.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to activate or deactivate a staff rule. Bound from the JSON body of AIRuleController.UpdateAIRuleStatus. A locked rule is refused and the attempt is recorded.
    /// </summary>
    public class AIRuleStatusDTO
    {
        /// <summary>
        /// Gets or sets the rule identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule is switched on (true) or off (false).
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The allowed values and the lengths of the guardrail rule columns (the columns and checks of AIAssistant.GuardrailRule).
    /// </summary>
    public static class AIRuleLimits
    {
        /// <summary>The longest rule code (AIAssistant.GuardrailRule.Code).</summary>
        public const int CodeMaxLength = 60;

        /// <summary>The characters of a rule code: capital letters, digits and the underscore (the table check).</summary>
        public const string CodePattern = "^[A-Z0-9_]+$";

        /// <summary>The size of the category column (AIAssistant.GuardrailRule.Category), the SQL parameter size.</summary>
        public const int CategoryMaxLength = 20;

        /// <summary>The size of the effect column (AIAssistant.GuardrailRule.Effect), the SQL parameter size.</summary>
        public const int EffectMaxLength = 20;

        /// <summary>The size of the subject column (AIAssistant.GuardrailRule.Subject), the SQL parameter size.</summary>
        public const int SubjectMaxLength = 20;

        /// <summary>The size of the verb column (AIAssistant.GuardrailRule.AppliesToVerb), the SQL parameter size.</summary>
        public const int VerbMaxLength = 10;

        /// <summary>The longest instruction (AIAssistant.GuardrailRule.InstructionEn).</summary>
        public const int InstructionMaxLength = 400;

        /// <summary>The longest user message (AIAssistant.GuardrailRule.MessageEn and MessageEs).</summary>
        public const int MessageMaxLength = 400;

        /// <summary>The highest field sensitivity a rule can name: 3 restricted.</summary>
        public const int SensitivityMax = 3;

        /// <summary>The categories (the table check CK_GuardrailRule_Category).</summary>
        public static readonly IReadOnlyCollection<string> Categories = ["DataIsolation", "Destructive", "Privacy", "Secrets", "Rights", "Confirmation", "Scope", "Tone"];

        /// <summary>The effects (the table check CK_GuardrailRule_Effect).</summary>
        public static readonly IReadOnlyCollection<string> Effects = ["Deny", "RequireConfirmation", "Mask", "Refuse", "Advise"];

        /// <summary>The effects that need a message for the user (every effect but Mask and Advise, the table check CK_GuardrailRule_MessageNeeded).</summary>
        public static readonly IReadOnlyCollection<string> EffectsWithMessage = ["Deny", "RequireConfirmation", "Refuse"];

        /// <summary>The subjects (the table check CK_GuardrailRule_Subject).</summary>
        public static readonly IReadOnlyCollection<string> Subjects = ["Action", "Data", "Tenant", "Secret", "Config", "Catalog", "Account", "Style", "Topic"];

        /// <summary>The catalog verbs (the table check CK_GuardrailRule_AppliesToVerb).</summary>
        public static readonly IReadOnlyCollection<string> Verbs = ["read", "create", "update", "delete", "approve", "other"];

        /// <summary>The portals a rule can be scoped to (the rows of AIAssistant.KnowledgePortal; the foreign key refuses any other code).</summary>
        public static readonly IReadOnlyCollection<string> Portals = ["diocese", "parish", "event", "congregation", "donor", "seminary"];

        /// <summary>The sort columns of the rule list (the whitelist of usp_Guardrail_Manage ActionId 5).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["Code", "Category", "Effect"];
    }
}
