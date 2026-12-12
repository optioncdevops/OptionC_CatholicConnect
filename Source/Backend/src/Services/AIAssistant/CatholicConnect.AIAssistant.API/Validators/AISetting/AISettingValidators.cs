namespace CatholicConnect.AIAssistant.API.Validators.AISetting
{
    /// <summary>
    /// FluentValidation validator for AISettingCodeDTO (reset one setting): the code is required, fits the column and is a setting of the catalog (the three security pins are not).
    /// </summary>
    public class AISettingCodeDTOValidator: AbstractValidator<AISettingCodeDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AISettingCodeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AISettingMessages.CodeRequired)
                .Must(code => code.Length <= AISettingLimits.CodeMaxLength).WithMessage(AISettingMessages.CodeTooLong)
                .Must(code => AISettingCatalog.Find(code) is not null).WithMessage(AISettingMessages.UnknownCode);
        }
    }

    /// <summary>
    /// FluentValidation validator for AISettingValueDTO (one setting to save): the code rules, a value that fits the column and a value that is of the type and inside the range the catalog gives the
    /// setting (a whole number, a decimal, on or off, a short text). The message names the setting and its limits.
    /// </summary>
    public class AISettingValueDTOValidator: AbstractValidator<AISettingValueDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AISettingValueDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AISettingCodeDTOValidator());
            RuleFor(input => input.Value).Must(value => value is not null && value.Length <= AISettingLimits.ValueMaxLength).WithMessage(AISettingMessages.ValueTooLong)
                .Must((input, value) => AISettingCatalog.Check(input.Code, value, out _) == AISettingCheckOutcome.Valid)
                .WithMessage(input => AISettingCatalog.Describe(input.Code, AISettingCatalog.Check(input.Code, input.Value, out _)));
        }
    }

    /// <summary>
    /// FluentValidation validator for AISettingUpdateDTO (save the changed settings): at least one setting and at most the limit, each code once, and every item held to the rules of
    /// AISettingValueDTOValidator.
    /// </summary>
    public class AISettingUpdateDTOValidator: AbstractValidator<AISettingUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AISettingUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Settings).Must(settings => settings is { Count: > 0 }).WithMessage(AISettingMessages.SettingsRequired)
                .Must(settings => settings.Count <= AISettingLimits.MaxItems).WithMessage(AISettingMessages.TooManySettings)
                .Must(settings => settings.Select(item => item.Code ?? string.Empty).Distinct(StringComparer.Ordinal).Count() == settings.Count).WithMessage(AISettingMessages.DuplicateCode);
            RuleForEach(input => input.Settings).SetValidator(new AISettingValueDTOValidator());
        }
    }
}
