namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Rules page: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AIRuleMessages
    {
        /// <summary>The rule identifier is missing or not positive.</summary>
        public const string IdRequired = "Select the rule.";

        /// <summary>The rule code is empty.</summary>
        public const string CodeRequired = "Enter the rule code.";

        /// <summary>The rule code is longer than the column.</summary>
        public const string CodeTooLong = "The rule code is too long.";

        /// <summary>The rule code holds a character other than capital letters, digits and the underscore.</summary>
        public const string CodeInvalid = "The rule code may hold capital letters, digits and the underscore only.";

        /// <summary>The category is not one of the allowed values.</summary>
        public const string CategoryInvalid = "Select a valid category.";

        /// <summary>The effect is not one of the allowed values.</summary>
        public const string EffectInvalid = "Select a valid effect.";

        /// <summary>The subject is not one of the allowed values.</summary>
        public const string SubjectInvalid = "Select a valid subject.";

        /// <summary>The portal is not one of the portals of the knowledge catalog.</summary>
        public const string PortalInvalid = "Select a valid portal.";

        /// <summary>The verb is not one of the catalog verbs.</summary>
        public const string VerbInvalid = "Select a valid verb.";

        /// <summary>The minimum sensitivity is not 0 to 3.</summary>
        public const string SensitivityInvalid = "The sensitivity must be 0, 1, 2 or 3.";

        /// <summary>The instruction is empty.</summary>
        public const string InstructionRequired = "Enter the instruction.";

        /// <summary>The instruction is longer than the column.</summary>
        public const string InstructionTooLong = "The instruction is too long.";

        /// <summary>The message is longer than the column.</summary>
        public const string MessageTooLong = "The message is too long.";

        /// <summary>The effect needs a message for the user and none was given.</summary>
        public const string MessageRequired = "Enter the message the user sees when this rule stops a step.";

        /// <summary>The instruction holds a control character (a line break or another non-printing character) or the | character that separates the fields of the rules pack.</summary>
        public const string InstructionInvalidCharacters = "The instruction must not contain line breaks, control characters or the | character.";

        /// <summary>A user message holds a control character (a line break or another non-printing character).</summary>
        public const string MessageInvalidCharacters = "The message must not contain line breaks or other control characters.";

        /// <summary>A search or filter value is not valid.</summary>
        public const string FilterInvalid = "The filter is not valid.";

        /// <summary>The rule does not exist.</summary>
        public const string RuleNotFound = "The rule was not found.";

        /// <summary>The rule code already exists.</summary>
        public const string CodeExists = "A rule with this code already exists.";

        /// <summary>The rule is a locked baseline rule: it can never be edited, switched off or deleted.</summary>
        public const string RuleLocked = "This rule is locked and cannot be changed.";

        /// <summary>A rule was switched on or off and nothing had to change.</summary>
        public const string NoChange = "The rule is already in this state.";
    }

    /// <summary>
    /// Log templates written by the rule service. None of them carries rule text.
    /// </summary>
    public static class AIRuleLogMessages
    {
        /// <summary>Reading the rule list failed; the argument is the user.</summary>
        public const string GetRulesFailed = "Reading the AI rules failed for user {UserId}.";

        /// <summary>Reading one rule failed; the arguments are the rule and the user.</summary>
        public const string GetRuleFailed = "Reading AI rule {RuleId} failed for user {UserId}.";

        /// <summary>Reading the history of a rule failed; the arguments are the rule and the user.</summary>
        public const string GetHistoryFailed = "Reading the history of AI rule {RuleId} failed for user {UserId}.";

        /// <summary>Reading the rules pack failed; the argument is the user.</summary>
        public const string GetPackFailed = "Reading the AI rules pack failed for user {UserId}.";

        /// <summary>Adding a rule failed; the argument is the user.</summary>
        public const string SaveRuleFailed = "Adding an AI rule failed for user {UserId}.";

        /// <summary>Changing a rule failed; the arguments are the rule and the user.</summary>
        public const string UpdateRuleFailed = "Changing AI rule {RuleId} failed for user {UserId}.";

        /// <summary>Switching a rule on or off failed; the arguments are the rule and the user.</summary>
        public const string UpdateStatusFailed = "Switching AI rule {RuleId} on or off failed for user {UserId}.";

        /// <summary>A change of a locked rule was refused; the arguments are the rule and the user.</summary>
        public const string LockedChangeRefused = "A change of locked AI rule {RuleId} was refused for user {UserId}.";
    }
}
