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
    /// FluentValidation validator for AICustomerBaseDTO: the language, text lengths, the models (at most 50, positive and distinct ids; the default model must be one of them) and the all-or-none consent record that the add and the edit form share.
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
            RuleFor(input => input.AssistantName).MaximumLength(AICustomerLimits.AssistantNameMaxLength).WithMessage(AICustomerMessages.AssistantNameTooLong);
            RuleFor(input => input.AssistantName).Must(name => !AIChatPrompt.HasControlCharacter(name)).WithMessage(AICustomerMessages.AssistantNameInvalidCharacters);
            RuleFor(input => input.AssistantName).Must(name => !AIChatRuleEngine.ContainsRulesChange(name)).WithMessage(AICustomerMessages.AssistantTextRulesChange);
            RuleFor(input => input.Greeting).MaximumLength(AICustomerLimits.GreetingMaxLength).WithMessage(AICustomerMessages.GreetingTooLong);
            RuleFor(input => input.Tone).MaximumLength(AICustomerLimits.ToneMaxLength).WithMessage(AICustomerMessages.ToneTooLong);
            RuleFor(input => input.Tone).Must(tone => !AIChatPrompt.HasControlCharacter(tone)).WithMessage(AICustomerMessages.ToneInvalidCharacters);
            RuleFor(input => input.Tone).Must(tone => !AIChatRuleEngine.ContainsRulesChange(tone)).WithMessage(AICustomerMessages.AssistantTextRulesChange);
            RuleFor(input => input.SupportContactTextEn).MaximumLength(AICustomerLimits.SupportTextMaxLength).WithMessage(AICustomerMessages.SupportTextTooLong);
            RuleFor(input => input.SupportContactTextEs).MaximumLength(AICustomerLimits.SupportTextMaxLength).WithMessage(AICustomerMessages.SupportTextTooLong);
            RuleFor(input => input.ModelIds).Must(ids => ids!.Length <= AICustomerLimits.MaxModelsPerCustomer).WithMessage(AICustomerMessages.ModelsTooMany)
                .Must(ids => ids!.All(id => id > 0)).WithMessage(AICustomerMessages.ModelIdInvalid)
                .Must(ids => ids!.Distinct().Count() == ids!.Length).WithMessage(AICustomerMessages.ModelsDuplicate)
                .When(input => input.ModelIds is not null);
            RuleFor(input => input.DefaultModelId).GreaterThan(0).When(input => input.DefaultModelId.HasValue).WithMessage(AICustomerMessages.ModelIdInvalid);
            RuleFor(input => input).Must(input => input.DefaultModelId is null || input.ModelIds?.Contains(input.DefaultModelId.Value) == true)
                .WithName(nameof(AICustomerBaseDTO.DefaultModelId)).WithMessage(AICustomerMessages.DefaultModelInvalid);
            RuleFor(input => input.ConsentProviderId).GreaterThan(0).When(input => input.ConsentProviderId.HasValue).WithMessage(AICustomerMessages.ConsentIncomplete);
            RuleFor(input => input.DataPolicyVersion).MaximumLength(AICustomerLimits.DataPolicyVersionMaxLength).WithMessage(AICustomerMessages.ConsentTextTooLong);
            RuleFor(input => input.AcceptedByName).MaximumLength(AICustomerLimits.AcceptedByNameMaxLength).WithMessage(AICustomerMessages.ConsentTextTooLong);
            RuleFor(input => input.ConsentReference).MaximumLength(AICustomerLimits.ConsentReferenceMaxLength).WithMessage(AICustomerMessages.ConsentTextTooLong);
            RuleFor(input => input).Must(input => !string.IsNullOrWhiteSpace(input.DataPolicyVersion) == !string.IsNullOrWhiteSpace(input.AcceptedByName) && !string.IsNullOrWhiteSpace(input.DataPolicyVersion) == input.AcceptedOn.HasValue)
                .WithName(nameof(AICustomerBaseDTO.DataPolicyVersion)).WithMessage(AICustomerMessages.ConsentIncomplete);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIAccountModelOptionQueryDTO: the account and the provider, when given, are positive.
    /// </summary>
    public class AIAccountModelOptionQueryDTOValidator: AbstractValidator<AIAccountModelOptionQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIAccountModelOptionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AccountId).GreaterThan(0).When(input => input.AccountId.HasValue).WithMessage(AICustomerMessages.AccountFilterInvalid);
            RuleFor(input => input.ProviderId).GreaterThan(0).When(input => input.ProviderId.HasValue).WithMessage(AICustomerMessages.ProviderFilterInvalid);
            RuleFor(input => input.ProviderIds).Matches(AICustomerLimits.ProviderIdListPattern).WithMessage(AICustomerMessages.ProviderIdsInvalid)
                .Must(ids => ids.Split(',').Length <= AICustomerLimits.MaxProviderIds).WithMessage(AICustomerMessages.ProviderIdsInvalid)
                .When(input => !string.IsNullOrEmpty(input.ProviderIds));
        }
    }

    /// <summary>
    /// FluentValidation validator for AIAccountKeyQueryDTO: the account is a positive number.
    /// </summary>
    public class AIAccountKeyQueryDTOValidator: AbstractValidator<AIAccountKeyQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIAccountKeyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AccountId).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIAccountPlatformKeyDTO: the account and the platform key are positive numbers.
    /// </summary>
    public class AIAccountPlatformKeyDTOValidator: AbstractValidator<AIAccountPlatformKeyDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIAccountPlatformKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AccountId).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
            RuleFor(input => input.CredentialId).GreaterThan(0).WithMessage(AICustomerMessages.PlatformCredentialInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIAccountPlatformKeyUpdateDTO: the rules of AIAccountPlatformKeyDTO (the switch itself is a boolean).
    /// </summary>
    public class AIAccountPlatformKeyUpdateDTOValidator: AbstractValidator<AIAccountPlatformKeyUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIAccountPlatformKeyUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIAccountPlatformKeyDTOValidator());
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
