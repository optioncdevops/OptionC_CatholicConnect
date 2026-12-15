namespace CatholicConnect.AIAssistant.API.Validators.AISecurity
{
    /// <summary>
    /// FluentValidation validator for AISecurityEventQueryDTO (the blocked request list): the shared paging rules, the portal, category and severity within their allowed values, a date range that is not
    /// reversed and a sort column of the list.
    /// </summary>
    public class AISecurityEventQueryDTOValidator: AbstractValidator<AISecurityEventQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AISecurityEventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Portal).Must(portal => AISecurityLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Portal)).WithMessage(AISecurityMessages.PortalInvalid);
            RuleFor(input => input.Category).Must(category => Enum.IsDefined((AISecurityCategory)category!.Value)).When(input => input.Category.HasValue).WithMessage(AISecurityMessages.CategoryInvalid);
            RuleFor(input => input.Severity).Must(severity => Enum.IsDefined((AISecuritySeverity)severity!.Value)).When(input => input.Severity.HasValue).WithMessage(AISecurityMessages.SeverityInvalid);
            RuleFor(input => input.ToDate).Must((input, toDate) => input.FromDate!.Value.Date <= toDate!.Value.Date).When(input => input.FromDate.HasValue && input.ToDate.HasValue).WithMessage(AISecurityMessages.DateRangeInvalid);
            RuleFor(input => input.SortBy).Must(column => AISecurityLimits.SortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AISecuritySummaryQueryDTO (the summary above the list): the portal within its allowed values and a date range that is not reversed.
    /// </summary>
    public class AISecuritySummaryQueryDTOValidator: AbstractValidator<AISecuritySummaryQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AISecuritySummaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Portal).Must(portal => AISecurityLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Portal)).WithMessage(AISecurityMessages.PortalInvalid);
            RuleFor(input => input.ToDate).Must((input, toDate) => input.FromDate!.Value.Date <= toDate!.Value.Date).When(input => input.FromDate.HasValue && input.ToDate.HasValue).WithMessage(AISecurityMessages.DateRangeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AISecurityReviewDTO (mark a blocked request reviewed, or reopen it): a positive event identifier and a note of at most 300 characters.
    /// </summary>
    public class AISecurityReviewDTOValidator: AbstractValidator<AISecurityReviewDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AISecurityReviewDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AISecurityMessages.IdRequired);
            RuleFor(input => input.Note).MaximumLength(AISecurityLimits.NoteMaxLength).WithMessage(AISecurityMessages.NoteTooLong);
        }
    }
}
