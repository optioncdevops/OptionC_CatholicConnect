namespace CatholicConnect.AIAssistant.API.Validators.AICustomerKey
{
    /// <summary>
    /// FluentValidation validator for AIKeyLimitModelDTO, the token limit and models every key input may carry: a limit from 0 to 1,000,000,000,000 (null or 0 means no limit), a period of 1 (Total) or
    /// 2 (Monthly) when given, at most 50 distinct positive model ids, and up to 20 new model codes (each trimmed, at most 100 characters, the same pattern as the model code of the AI Providers page, distinct without regard to case, and with the model ids at most 50 models in all). A limit above 0 with no period is allowed (the service uses Total).
    /// </summary>
    public class AIKeyLimitModelDTOValidator: AbstractValidator<AIKeyLimitModelDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKeyLimitModelDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.TokenLimit).InclusiveBetween(0L, AIKeyLimits.TokenLimitMax).When(input => input.TokenLimit.HasValue).WithMessage(AICustomerKeyMessages.TokenLimitOutOfRange);
            RuleFor(input => input.LimitPeriod).Must(period => period is AIKeyLimits.PeriodTotal or AIKeyLimits.PeriodMonthly).When(input => input.LimitPeriod.HasValue).WithMessage(AICustomerKeyMessages.LimitPeriodInvalid);
            RuleFor(input => input.ModelIds).Must(ids => ids!.Length <= AIKeyLimits.MaxModelsPerKey).WithMessage(AICustomerKeyMessages.ModelsTooMany)
                .Must(ids => ids!.All(id => id > 0)).WithMessage(AICustomerKeyMessages.ModelIdInvalid)
                .Must(ids => ids!.Distinct().Count() == ids!.Length).WithMessage(AICustomerKeyMessages.ModelsDuplicate)
                .When(input => input.ModelIds is not null);
            RuleFor(input => input.NewModelCodes).Must(codes => codes!.Length <= AIKeyLimits.MaxNewModelCodes).WithMessage(AICustomerKeyMessages.NewModelCodesTooMany)
                .Must(codes => codes!.All(code => code is null || code.Trim().Length <= AIProviderLimits.ModelCodeMaxLength)).WithMessage(AIProviderMessages.ModelCodeTooLong)
                .Must(codes => codes!.All(code => code is not null && Regex.IsMatch(code.Trim(), AIProviderLimits.ModelCodePattern, RegexOptions.None, TimeSpan.FromMilliseconds(250)))).WithMessage(AIProviderMessages.ModelCodeInvalid)
                .Must(codes => codes!.Select(code => code.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == codes!.Length).WithMessage(AICustomerKeyMessages.NewModelCodesDuplicate)
                .Must((input, codes) => (input.ModelIds?.Length ?? 0) + codes!.Length <= AIKeyLimits.MaxModelsPerKey).WithMessage(AICustomerKeyMessages.ModelsTooMany)
                .When(input => input.NewModelCodes is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerApiKeyBaseDTO: a positive account and provider and a label that fits its column.
    /// </summary>
    public class AICustomerApiKeyBaseDTOValidator: AbstractValidator<AICustomerApiKeyBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerApiKeyBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIKeyLimitModelDTOValidator());
            RuleFor(input => input.AccountId).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
            RuleFor(input => input.ProviderId).GreaterThan(0).WithMessage(AICustomerKeyMessages.ProviderRequired);
            RuleFor(input => input.Label).Must(label => label!.Trim().Length <= AICustomerApiKeyLimits.LabelMaxLength).When(input => input.Label is not null).WithMessage(AICustomerKeyMessages.LabelTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerApiKeyDTO (save a client key): the shared rules and the key itself: required, 8 to 500 characters once trimmed, and no whitespace or
    /// control character inside. The message never repeats the key.
    /// </summary>
    public class AICustomerApiKeyDTOValidator: AbstractValidator<AICustomerApiKeyDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerApiKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AICustomerApiKeyBaseDTOValidator());
            RuleFor(input => input.ApiKey).Must(key => !string.IsNullOrWhiteSpace(key)).WithMessage(AICustomerKeyMessages.ApiKeyRequired)
                .Must(key => key.Trim().Length >= AICustomerApiKeyLimits.ApiKeyMinLength).WithMessage(AICustomerKeyMessages.ApiKeyTooShort)
                .Must(key => key.Trim().Length <= AICustomerApiKeyLimits.ApiKeyMaxLength).WithMessage(AICustomerKeyMessages.ApiKeyTooLong)
                .Must(key => !key.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).WithMessage(AICustomerKeyMessages.ApiKeyInvalidCharacters);
        }
    }
    /// <summary>
    /// FluentValidation validator for AIPlatformKeyDTO (add a platform key): a positive provider, a label that is required and fits its column, and the key itself: required, 8 to 512 characters once trimmed, and no
    /// whitespace or control character inside. The message never repeats the key.
    /// </summary>
    public class AIPlatformKeyDTOValidator: AbstractValidator<AIPlatformKeyDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIPlatformKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIKeyLimitModelDTOValidator());
            RuleFor(input => input.ProviderId).GreaterThan(0).WithMessage(AICustomerKeyMessages.ProviderRequired);
            RuleFor(input => input.Label).Must(label => !string.IsNullOrWhiteSpace(label)).WithMessage(AICustomerKeyMessages.PlatformKeyLabelRequired)
                .Must(label => label.Trim().Length <= AIPlatformKeyLimits.LabelMaxLength).WithMessage(AICustomerKeyMessages.LabelTooLong);
            RuleFor(input => input.ApiKey).Must(key => !string.IsNullOrWhiteSpace(key)).WithMessage(AICustomerKeyMessages.ApiKeyRequired)
                .Must(key => key.Trim().Length >= AIPlatformKeyLimits.ApiKeyMinLength).WithMessage(AICustomerKeyMessages.ApiKeyTooShort)
                .Must(key => key.Trim().Length <= AIPlatformKeyLimits.ApiKeyMaxLength).WithMessage(AICustomerKeyMessages.ApiKeyTooLong)
                .Must(key => !key.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).WithMessage(AICustomerKeyMessages.ApiKeyInvalidCharacters);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKeyUpdateDTO (edit a key): a positive key id, the rules of the token limit and models, an optional label that fits its column, and an optional key value: when one is given (not
    /// blank) it is 8 to 512 characters once trimmed, the widest bound of the two add paths, with no whitespace or control character inside. Whether the key is a platform key (a label is required, 512 characters) or a
    /// client key (500 characters) is known only to the service, which checks those two rules once it has read the key. The message never repeats the key.
    /// </summary>
    public class AIKeyUpdateDTOValidator: AbstractValidator<AIKeyUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKeyUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIKeyLimitModelDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AICustomerKeyMessages.KeyIdRequired);
            RuleFor(input => input.Label).Must(label => label!.Trim().Length <= AICustomerApiKeyLimits.LabelMaxLength).When(input => input.Label is not null).WithMessage(AICustomerKeyMessages.LabelTooLong);
            RuleFor(input => input.ApiKey).Must(key => key!.Trim().Length >= AIPlatformKeyLimits.ApiKeyMinLength).WithMessage(AICustomerKeyMessages.ApiKeyTooShort)
                .Must(key => key!.Trim().Length <= AIPlatformKeyLimits.ApiKeyMaxLength).WithMessage(AICustomerKeyMessages.ApiKeyTooLong)
                .Must(key => !key!.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).WithMessage(AICustomerKeyMessages.ApiKeyInvalidCharacters)
                .When(input => !string.IsNullOrWhiteSpace(input.ApiKey));
        }
    }
}
