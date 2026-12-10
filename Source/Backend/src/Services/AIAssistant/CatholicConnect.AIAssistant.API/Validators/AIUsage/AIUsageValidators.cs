namespace CatholicConnect.AIAssistant.API.Validators.AIUsage
{
    /// <summary>
    /// FluentValidation validator for AIUsageRangeDTO: the shared paging rules, and when both days are given the first is not after the last and the range is at most 400 days, so a query
    /// never scans the history of many years at once.
    /// </summary>
    public class AIUsageRangeDTOValidator: AbstractValidator<AIUsageRangeDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIUsageRangeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DateTo).Must((input, last) => input.DateFrom!.Value.Date <= last!.Value.Date).When(input => input.DateFrom.HasValue && input.DateTo.HasValue).WithMessage(AIUsageMessages.DateRangeInvalid);
            RuleFor(input => input.DateTo).Must((input, last) => (last!.Value.Date - input.DateFrom!.Value.Date).TotalDays < AIUsageLimits.MaxRangeDays).When(input => input.DateFrom.HasValue && input.DateTo.HasValue && input.DateFrom.Value.Date <= input.DateTo.Value.Date).WithMessage(AIUsageMessages.DateRangeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIUsageQueryDTO (the usage list): the range rules, positive account and model filters, a status of 1 to 3 and a sort column of the list.
    /// </summary>
    public class AIUsageQueryDTOValidator: AbstractValidator<AIUsageQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIUsageQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIUsageRangeDTOValidator());
            RuleFor(input => input.AccountId).GreaterThan(0).When(input => input.AccountId.HasValue).WithMessage(AIUsageMessages.FilterIdInvalid);
            RuleFor(input => input.ModelId).GreaterThan(0).When(input => input.ModelId.HasValue).WithMessage(AIUsageMessages.FilterIdInvalid);
            RuleFor(input => input.Status).Must(status => status is AIUsageOutcome.Ok or AIUsageOutcome.Error or AIUsageOutcome.Blocked).When(input => input.Status.HasValue).WithMessage(AIUsageMessages.StatusInvalid);
            RuleFor(input => input.SortBy).Must(column => AIUsageLimits.ListSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIUsageSummaryQueryDTO (the usage summary): the range rules, both the first and the last day required (a summary adds up the usage of a period, never of the
    /// whole history), and a sort column of the summary.
    /// </summary>
    public class AIUsageSummaryQueryDTOValidator: AbstractValidator<AIUsageSummaryQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIUsageSummaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIUsageRangeDTOValidator());
            RuleFor(input => input.DateFrom).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.DateTo).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.SortBy).Must(column => AIUsageLimits.SummarySortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }
}
