using CatholicConnect.AIAssistant.API.Validators.AIUsage;

namespace CatholicConnect.AIAssistant.API.Validators.AICustomerReport
{
    /// <summary>
    /// FluentValidation validator for AICustomerReportQueryDTO (the AI Customer Report): the date range rules of the usage reports (the first and the last day required, the first not after the last, at
    /// most 400 days), a kind of customer of 1 or 2, a usage filter of 1 or 2 and a sort column of the report.
    /// </summary>
    public class AICustomerReportQueryDTOValidator: AbstractValidator<AICustomerReportQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AICustomerReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIUsageRangeDTOValidator());
            RuleFor(input => input.DateFrom).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.DateTo).NotNull().WithMessage(AIUsageMessages.DateRangeRequired);
            RuleFor(input => input.TenantType).Must(type => type is AIAssistantTenantType.Diocese or AIAssistantTenantType.Parish).When(input => input.TenantType.HasValue).WithMessage(AICustomerMessages.TenantTypeInvalid);
            RuleFor(input => input.Usage).Must(usage => usage is AICustomerReportUsage.WithUsage or AICustomerReportUsage.NoUsage).When(input => input.Usage.HasValue).WithMessage(AICustomerReportMessages.UsageInvalid);
            RuleFor(input => input.SortBy).Must(column => AICustomerReportLimits.SortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }
}
