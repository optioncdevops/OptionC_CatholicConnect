namespace CatholicConnect.AIAssistant.API.Validators.AICustomer
{
    /// <summary>
    /// FluentValidation validator for AICustomerUserBaseDTO: the account identifier is a positive number.
    /// </summary>
    public class AICustomerUserBaseDTOValidator: AbstractValidator<AICustomerUserBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerUserBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AccountId).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerUserDTO (allow or stop one user): the account, a positive user identifier and a known language.
    /// </summary>
    public class AICustomerUserDTOValidator: AbstractValidator<AICustomerUserDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerUserDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AICustomerUserBaseDTOValidator());
            RuleFor(input => input.UserId).GreaterThan(0).WithMessage(AICustomerMessages.UserRequired);
            RuleFor(input => input.Language).Must(language => language is AIAssistantLanguage.English or AIAssistantLanguage.Spanish).When(input => input.Language is not null).WithMessage(AICustomerMessages.LanguageInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerUserSetDTO (replace the allowed set): the account, a bounded list and positive user identifiers.
    /// </summary>
    public class AICustomerUserSetDTOValidator: AbstractValidator<AICustomerUserSetDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerUserSetDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AICustomerUserBaseDTOValidator());
            RuleFor(input => input.UserIds).NotNull().WithMessage(AICustomerMessages.UserRequired);
            RuleFor(input => input.UserIds.Count).LessThanOrEqualTo(AICustomerLimits.MaxUsersPerRequest).When(input => input.UserIds is not null).WithMessage(AICustomerMessages.TooManyUsers);
            RuleForEach(input => input.UserIds).GreaterThan(0).WithMessage(AICustomerMessages.UserIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerUserQueryDTO: the shared paging, search and sort rules, the account and the filters.
    /// </summary>
    public class AICustomerUserQueryDTOValidator: AbstractValidator<AICustomerUserQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerUserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.AccountId).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
            RuleFor(input => input.ParishId).GreaterThan(0).When(input => input.ParishId.HasValue).WithMessage(AICustomerMessages.ParishRequired);
        }
    }
}
