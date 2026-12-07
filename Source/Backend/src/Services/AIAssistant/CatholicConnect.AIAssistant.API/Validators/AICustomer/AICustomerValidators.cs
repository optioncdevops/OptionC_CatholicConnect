namespace CatholicConnect.AIAssistant.API.Validators.AICustomer
{
    /// <summary>
    /// FluentValidation validator for AICustomerKeyDTO: the account identifier is a positive number.
    /// </summary>
    public class AICustomerKeyDTOValidator: AbstractValidator<AICustomerKeyDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerBaseDTO: the language, key mode, text lengths and the all-or-none consent record that the add and the edit form share.
    /// </summary>
    public class AICustomerBaseDTOValidator: AbstractValidator<AICustomerBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DefaultLanguage).Must(language => language is AIAssistantLanguage.English or AIAssistantLanguage.Spanish or AIAssistantLanguage.Auto).WithMessage(AICustomerMessages.LanguageInvalid);
            RuleFor(input => input.KeyMode).Must(mode => mode is AIAssistantKeyMode.Platform or AIAssistantKeyMode.Client).WithMessage(AICustomerMessages.KeyModeInvalid);
            RuleFor(input => input.PlatformCredentialId).GreaterThan(0).When(input => input.PlatformCredentialId.HasValue).WithMessage(AICustomerMessages.PlatformCredentialInvalid);
            RuleFor(input => input.AssistantName).MaximumLength(AICustomerLimits.AssistantNameMaxLength).WithMessage(AICustomerMessages.AssistantNameTooLong);
            RuleFor(input => input.Greeting).MaximumLength(AICustomerLimits.GreetingMaxLength).WithMessage(AICustomerMessages.GreetingTooLong);
            RuleFor(input => input.Tone).MaximumLength(AICustomerLimits.ToneMaxLength).WithMessage(AICustomerMessages.ToneTooLong);
            RuleFor(input => input.SupportContactTextEn).MaximumLength(AICustomerLimits.SupportTextMaxLength).WithMessage(AICustomerMessages.SupportTextTooLong);
            RuleFor(input => input.SupportContactTextEs).MaximumLength(AICustomerLimits.SupportTextMaxLength).WithMessage(AICustomerMessages.SupportTextTooLong);
            RuleFor(input => input.ConsentProviderId).GreaterThan(0).When(input => input.ConsentProviderId.HasValue).WithMessage(AICustomerMessages.ConsentIncomplete);
            RuleFor(input => input.DataPolicyVersion).MaximumLength(AICustomerLimits.DataPolicyVersionMaxLength).WithMessage(AICustomerMessages.ConsentTextTooLong);
            RuleFor(input => input.AcceptedByName).MaximumLength(AICustomerLimits.AcceptedByNameMaxLength).WithMessage(AICustomerMessages.ConsentTextTooLong);
            RuleFor(input => input.ConsentReference).MaximumLength(AICustomerLimits.ConsentReferenceMaxLength).WithMessage(AICustomerMessages.ConsentTextTooLong);
            RuleFor(input => input).Must(input => !string.IsNullOrWhiteSpace(input.DataPolicyVersion) == !string.IsNullOrWhiteSpace(input.AcceptedByName) && !string.IsNullOrWhiteSpace(input.DataPolicyVersion) == input.AcceptedOn.HasValue)
                .WithName(nameof(AICustomerBaseDTO.DataPolicyVersion)).WithMessage(AICustomerMessages.ConsentIncomplete);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerDTO (the add form): the shared rules, a diocese or parish kind and the matching diocese or parish.
    /// </summary>
    public class AICustomerDTOValidator: AbstractValidator<AICustomerDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AICustomerBaseDTOValidator());
            RuleFor(input => input.TenantType).Must(type => type is AIAssistantTenantType.Diocese or AIAssistantTenantType.Parish).WithMessage(AICustomerMessages.TenantTypeInvalid);
            RuleFor(input => input.DioceseId).NotNull().WithMessage(AICustomerMessages.DioceseRequired).GreaterThan(0).WithMessage(AICustomerMessages.DioceseRequired).When(input => input.TenantType == AIAssistantTenantType.Diocese);
            RuleFor(input => input.ParishId).NotNull().WithMessage(AICustomerMessages.ParishRequired).GreaterThan(0).WithMessage(AICustomerMessages.ParishRequired).When(input => input.TenantType == AIAssistantTenantType.Parish);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerUpdateDTO (the edit form): the shared rules and a positive identifier.
    /// </summary>
    public class AICustomerUpdateDTOValidator: AbstractValidator<AICustomerUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AICustomerBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerQueryDTO: the shared paging, search and sort rules and the filters.
    /// </summary>
    public class AICustomerQueryDTOValidator: AbstractValidator<AICustomerQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.TenantType).Must(type => type is AIAssistantTenantType.Diocese or AIAssistantTenantType.Parish).When(input => input.TenantType.HasValue).WithMessage(AICustomerMessages.TenantTypeInvalid);
            RuleFor(input => input.DioceseId).GreaterThan(0).When(input => input.DioceseId.HasValue).WithMessage(AICustomerMessages.DioceseRequired);
            RuleFor(input => input.Status).InclusiveBetween(AICustomerLimits.StatusMin, AICustomerLimits.StatusMax).When(input => input.Status.HasValue).WithMessage(AICustomerMessages.StatusInvalid);
        }
    }
}
