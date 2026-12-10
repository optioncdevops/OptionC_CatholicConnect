namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIRule
{
    /// <summary>
    /// One row of the rule list: the columns a grid shows. Mapped by Dapper from AIAssistant.usp_Guardrail_Manage (ActionId 5).
    /// </summary>
    public class AIRuleBaseResult
    {
        /// <summary>
        /// Gets or sets the rule identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the rule code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the effect.
        /// </summary>
        public string Effect { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what the rule is about.
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the portal the rule applies to; null for every portal.
        /// </summary>
        public string? PortalScope { get; set; }

        /// <summary>
        /// Gets or sets the catalog verb the rule applies to; null for any.
        /// </summary>
        public string? AppliesToVerb { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule applies to any verb that changes data.
        /// </summary>
        public bool AppliesToChange { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule applies only to a destructive action.
        /// </summary>
        public bool AppliesToDestructive { get; set; }

        /// <summary>
        /// Gets or sets the lowest field sensitivity the rule applies to; null for any.
        /// </summary>
        public int? MinSensitivity { get; set; }

        /// <summary>
        /// Gets or sets the instruction the model reads.
        /// </summary>
        public string InstructionEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the Spanish text was reviewed by a native speaker.
        /// </summary>
        public bool IsSpanishReviewed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule is a locked baseline rule: it can never be edited, switched off or deleted.
        /// </summary>
        public bool IsLocked { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rule is active (in the rules pack).
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the number of edits of the rule (1 on insert).
        /// </summary>
        public int Version { get; set; }

        /// <summary>
        /// Gets or sets when the rule was last changed (UTC); null when it never was.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// One rule with its texts and audit columns. Mapped by Dapper from AIAssistant.usp_Guardrail_Manage (ActionId 4).
    /// </summary>
    public class AIRuleResult: AIRuleBaseResult
    {
        /// <summary>
        /// Gets or sets the English text shown to the user when the rule stops a step.
        /// </summary>
        public string? MessageEn { get; set; }

        /// <summary>
        /// Gets or sets the Spanish text shown to the user when the rule stops a step.
        /// </summary>
        public string? MessageEs { get; set; }

        /// <summary>
        /// Gets or sets the staff user (an Acutis user id) who added the rule; null for a seeded rule.
        /// </summary>
        public int? CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets when the rule was added (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the staff user who last changed the rule.
        /// </summary>
        public int? UpdatedBy { get; set; }
    }

    /// <summary>
    /// One entry of the history of a rule: an append-only record of every change and every refused attempt. Mapped by Dapper from AIAssistant.usp_Guardrail_Manage (ActionId 8).
    /// </summary>
    public class AIRuleHistoryResult
    {
        /// <summary>
        /// Gets or sets the history entry identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the kind of entry: Seeded, Added, Updated, Activated, Deactivated or Refused.
        /// </summary>
        public string EventType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the JSON of the rule before the change; null for an add.
        /// </summary>
        public string? BeforeJson { get; set; }

        /// <summary>
        /// Gets or sets the JSON of the rule after the change, or of the refused attempt.
        /// </summary>
        public string? AfterJson { get; set; }

        /// <summary>
        /// Gets or sets the staff user who made the change; null for a seeded rule.
        /// </summary>
        public int? ChangedBy { get; set; }

        /// <summary>
        /// Gets or sets when the entry was written (UTC).
        /// </summary>
        public DateTime ChangedAt { get; set; }
    }

    /// <summary>
    /// The rules pack the model reads, exactly as the chat reads it. Mapped by Dapper from AIAssistant.usp_Guardrail_Manage (ActionId 7).
    /// </summary>
    public class AIRulesPackResult
    {
        /// <summary>
        /// Gets or sets the number of active rules in the pack.
        /// </summary>
        public int RuleCount { get; set; }

        /// <summary>
        /// Gets or sets the pack text: one line per rule, locked rules first.
        /// </summary>
        public string PackText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the estimated tokens of the pack.
        /// </summary>
        public int PackTokenEstimate { get; set; }

        /// <summary>
        /// Gets or sets the legend that describes the format of the packs.
        /// </summary>
        public string LegendText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the configuration version the pack was read at.
        /// </summary>
        public int ConfigVersion { get; set; }
    }

    /// <summary>
    /// The outcome of a rule change (usp_Guardrail_Manage ActionId 1, 2 and 6) that the service maps to a status code. The procedure answers Id (add) or RowsAffected (change).
    /// </summary>
    public static class AIRuleOutcome
    {
        /// <summary>The rule is locked: the change is refused and the attempt is recorded.</summary>
        public const int Locked = -1;

        /// <summary>The rule does not exist.</summary>
        public const int NotFound = -2;

        /// <summary>Adding a rule: the code already exists (a locked rule's code too).</summary>
        public const int Duplicate = -3;

        /// <summary>Switching a rule on or off: it already was in that state, nothing was written.</summary>
        public const int NoChange = 0;
    }
}
