namespace CatholicConnect.AIAssistant.API.Validators.AIQuestion
{
    /// <summary>
    /// FluentValidation validator for AIQuestionQueryDTO (the top questions list): the shared paging rules, every filter within its allowed values (portal, page route, language) and a sort column of the list.
    /// </summary>
    public class AIQuestionQueryDTOValidator: AbstractValidator<AIQuestionQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIQuestionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PortalCode).Must(portal => AIRuleLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.PortalCode)).WithMessage(AIQuestionMessages.PortalInvalid);
            RuleFor(input => input.RoutePath).MaximumLength(AIFaqLimits.RoutePathMaxLength).WithMessage(AIQuestionMessages.RoutePathInvalid)
                .Must(route => route.Trim().StartsWith('/') && !route.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).When(input => !string.IsNullOrWhiteSpace(input.RoutePath)).WithMessage(AIQuestionMessages.RoutePathInvalid);
            RuleFor(input => input.Language).Must(language => AIFaqLimits.Languages.Contains(language!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Language)).WithMessage(AIQuestionMessages.LanguageInvalid);
            RuleFor(input => input.SortBy).Must(column => AIQuestionLimits.SortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIQuestionIdDTO (get one asked question, make a FAQ entry from it): a positive statistic identifier.
    /// </summary>
    public class AIQuestionIdDTOValidator: AbstractValidator<AIQuestionIdDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIQuestionIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIQuestionMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIQuestionDismissDTO (hide an asked question, or show it again): a positive statistic identifier.
    /// </summary>
    public class AIQuestionDismissDTOValidator: AbstractValidator<AIQuestionDismissDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIQuestionDismissDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIQuestionMessages.IdRequired);
        }
    }
}
