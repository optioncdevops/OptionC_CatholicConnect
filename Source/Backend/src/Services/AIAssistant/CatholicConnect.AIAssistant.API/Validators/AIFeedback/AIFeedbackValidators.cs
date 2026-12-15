using CatholicConnect.AIAssistant.API.Validators.AIUsage;

namespace CatholicConnect.AIAssistant.API.Validators.AIFeedback
{
    /// <summary>
    /// FluentValidation validator for AIFeedbackSummaryQueryDTO (the AI Feedback summary): both days required, the first not after the last, a range of at most 400 days, a kind of customer of 1 or 2 and
    /// a portal of diocese or parish.
    /// </summary>
    public class AIFeedbackSummaryQueryDTOValidator: AbstractValidator<AIFeedbackSummaryQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFeedbackSummaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DateFrom).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.DateTo).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.DateTo).Must((input, last) => input.DateFrom!.Value.Date <= last!.Value.Date).When(input => input.DateFrom.HasValue && input.DateTo.HasValue).WithMessage(AIUsageMessages.DateRangeInvalid);
            RuleFor(input => input.DateTo).Must((input, last) => (last!.Value.Date - input.DateFrom!.Value.Date).TotalDays < AIUsageLimits.MaxRangeDays).When(input => input.DateFrom.HasValue && input.DateTo.HasValue && input.DateFrom.Value.Date <= input.DateTo.Value.Date).WithMessage(AIUsageMessages.DateRangeTooLong);
            RuleFor(input => input.TenantType).Must(type => type is AIAssistantTenantType.Diocese or AIAssistantTenantType.Parish).When(input => input.TenantType.HasValue).WithMessage(AICustomerMessages.TenantTypeInvalid);
            RuleFor(input => input.Portal).Must(portal => AISecurityLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Portal)).WithMessage(AISecurityMessages.PortalInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFeedbackListQueryDTO (the ratings list): the date range rules of the usage reports (both days required), a rating of 1 or 2, a kind of customer of 1 or 2, a portal
    /// of diocese or parish and a sort column of the list.
    /// </summary>
    public class AIFeedbackListQueryDTOValidator: AbstractValidator<AIFeedbackListQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFeedbackListQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIUsageRangeDTOValidator());
            RuleFor(input => input.DateFrom).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.DateTo).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.Rating).Must(rating => rating is AIFeedbackRating.Up or AIFeedbackRating.Down).When(input => input.Rating.HasValue).WithMessage(AIFeedbackMessages.RatingInvalid);
            RuleFor(input => input.TenantType).Must(type => type is AIAssistantTenantType.Diocese or AIAssistantTenantType.Parish).When(input => input.TenantType.HasValue).WithMessage(AICustomerMessages.TenantTypeInvalid);
            RuleFor(input => input.Portal).Must(portal => AISecurityLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Portal)).WithMessage(AISecurityMessages.PortalInvalid);
            RuleFor(input => input.SortBy).Must(column => AIFeedbackLimits.ListSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFeedbackQuestionListQueryDTO (the questions the thumbs touched): the shared paging rules, a portal of diocese or parish, a status of 1 to 3 and a sort column of the list.
    /// </summary>
    public class AIFeedbackQuestionListQueryDTOValidator: AbstractValidator<AIFeedbackQuestionListQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFeedbackQuestionListQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Portal).Must(portal => AISecurityLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Portal)).WithMessage(AISecurityMessages.PortalInvalid);
            RuleFor(input => input.Status).Must(status => status is AIFeedbackQuestionStatus.Learned or AIFeedbackQuestionStatus.Blocked or AIFeedbackQuestionStatus.Waiting).When(input => input.Status.HasValue).WithMessage(AIFeedbackMessages.StatusInvalid);
            RuleFor(input => input.SortBy).Must(column => AIFeedbackLimits.QuestionSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }
}
