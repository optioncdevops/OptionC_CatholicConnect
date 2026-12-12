namespace CatholicConnect.AIAssistant.API.Validators.AIRule
{
    /// <summary>
    /// FluentValidation validator for AIRuleQueryDTO (the rule list): the shared paging rules, every filter within its allowed values (category, effect, subject, portal) and a sort column of the list.
    /// </summary>
    public class AIRuleQueryDTOValidator: AbstractValidator<AIRuleQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Category).Must(category => AIRuleLimits.Categories.Contains(category!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Category)).WithMessage(AIRuleMessages.CategoryInvalid);
            RuleFor(input => input.Effect).Must(effect => AIRuleLimits.Effects.Contains(effect!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Effect)).WithMessage(AIRuleMessages.EffectInvalid);
            RuleFor(input => input.Subject).Must(subject => AIRuleLimits.Subjects.Contains(subject!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Subject)).WithMessage(AIRuleMessages.SubjectInvalid);
            RuleFor(input => input.PortalScope).Must(portal => AIRuleLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.PortalScope)).WithMessage(AIRuleMessages.PortalInvalid);
            RuleFor(input => input.SortBy).Must(column => AIRuleLimits.SortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRuleHistoryQueryDTO (the history of a rule): the shared paging rules and a positive rule identifier.
    /// </summary>
    public class AIRuleHistoryQueryDTOValidator: AbstractValidator<AIRuleHistoryQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleHistoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIRuleMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRuleIdDTO (get one rule): a positive rule identifier.
    /// </summary>
    public class AIRuleIdDTOValidator: AbstractValidator<AIRuleIdDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIRuleMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRulesPackQueryDTO (the rules pack preview): a portal, when given, is one of the portals of the knowledge catalog.
    /// </summary>
    public class AIRulesPackQueryDTOValidator: AbstractValidator<AIRulesPackQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRulesPackQueryDTOValidator()
        {
            RuleFor(input => input.PortalScope).Must(portal => AIRuleLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.PortalScope)).WithMessage(AIRuleMessages.PortalInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRuleBaseDTO, the rules every rule input shares: category, effect and subject from their allowed values, a portal and a verb from theirs (both optional), a minimum
    /// sensitivity of 0 to 3, an instruction that fits its column and is one clean line (it goes into the rules pack, whose fields are separated by |), and the user messages: required when the effect stops or
    /// asks (Deny, RequireConfirmation, Refuse, the table rule CK_GuardrailRule_MessageNeeded), within their columns, with no control character. There is no account, diocese or parish rule: Phase 1 has
    /// global rules only.
    /// </summary>
    public class AIRuleBaseDTOValidator: AbstractValidator<AIRuleBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Category).Must(category => !string.IsNullOrWhiteSpace(category) && AIRuleLimits.Categories.Contains(category.Trim())).WithMessage(AIRuleMessages.CategoryInvalid);
            RuleFor(input => input.Effect).Must(effect => !string.IsNullOrWhiteSpace(effect) && AIRuleLimits.Effects.Contains(effect.Trim())).WithMessage(AIRuleMessages.EffectInvalid);
            RuleFor(input => input.Subject).Must(subject => !string.IsNullOrWhiteSpace(subject) && AIRuleLimits.Subjects.Contains(subject.Trim())).WithMessage(AIRuleMessages.SubjectInvalid);
            RuleFor(input => input.PortalScope).Must(portal => AIRuleLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.PortalScope)).WithMessage(AIRuleMessages.PortalInvalid);
            RuleFor(input => input.AppliesToVerb).Must(verb => AIRuleLimits.Verbs.Contains(verb!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.AppliesToVerb)).WithMessage(AIRuleMessages.VerbInvalid);
            RuleFor(input => input.MinSensitivity).InclusiveBetween(0, AIRuleLimits.SensitivityMax).When(input => input.MinSensitivity.HasValue).WithMessage(AIRuleMessages.SensitivityInvalid);
            RuleFor(input => input.InstructionEn).Must(instruction => !string.IsNullOrWhiteSpace(instruction)).WithMessage(AIRuleMessages.InstructionRequired)
                .Must(instruction => instruction.Trim().Length <= AIRuleLimits.InstructionMaxLength).WithMessage(AIRuleMessages.InstructionTooLong)
                .Must(instruction => !instruction.Any(character => char.IsControl(character) || character == '|')).WithMessage(AIRuleMessages.InstructionInvalidCharacters);
            RuleFor(input => input.MessageEn).Must(message => !string.IsNullOrWhiteSpace(message)).When(input => AIRuleLimits.EffectsWithMessage.Contains(input.Effect)).WithMessage(AIRuleMessages.MessageRequired);
            RuleFor(input => input.MessageEn).Must(message => message!.Trim().Length <= AIRuleLimits.MessageMaxLength).When(input => !string.IsNullOrWhiteSpace(input.MessageEn)).WithMessage(AIRuleMessages.MessageTooLong)
                .Must(message => !message!.Any(char.IsControl)).When(input => !string.IsNullOrWhiteSpace(input.MessageEn)).WithMessage(AIRuleMessages.MessageInvalidCharacters);
            RuleFor(input => input.MessageEs).Must(message => message!.Trim().Length <= AIRuleLimits.MessageMaxLength).When(input => !string.IsNullOrWhiteSpace(input.MessageEs)).WithMessage(AIRuleMessages.MessageTooLong)
                .Must(message => !message!.Any(char.IsControl)).When(input => !string.IsNullOrWhiteSpace(input.MessageEs)).WithMessage(AIRuleMessages.MessageInvalidCharacters);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRuleDTO (add a staff rule): the shared rules and a rule code of capital letters, digits and the underscore within its column.
    /// </summary>
    public class AIRuleDTOValidator: AbstractValidator<AIRuleDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIRuleBaseDTOValidator());
            RuleFor(input => input.Code).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AIRuleMessages.CodeRequired)
                .Must(code => code.Length <= AIRuleLimits.CodeMaxLength).WithMessage(AIRuleMessages.CodeTooLong)
                .Matches(AIRuleLimits.CodePattern).WithMessage(AIRuleMessages.CodeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRuleUpdateDTO (change a staff rule): the shared rules and a positive rule identifier. A locked rule passes validation and is refused by the service and the procedure.
    /// </summary>
    public class AIRuleUpdateDTOValidator: AbstractValidator<AIRuleUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIRuleBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIRuleMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIRuleStatusDTO (switch a staff rule on or off): a positive rule identifier.
    /// </summary>
    public class AIRuleStatusDTOValidator: AbstractValidator<AIRuleStatusDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIRuleStatusDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIRuleMessages.IdRequired);
        }
    }
}
