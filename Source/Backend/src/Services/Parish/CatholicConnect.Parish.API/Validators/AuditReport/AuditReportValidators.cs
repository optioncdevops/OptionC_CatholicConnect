namespace CatholicConnect.Parish.API.Validators.AuditReport
{
    /// <summary>
    /// FluentValidation validator for AuditReportQueryDTO: both years from 1800 to 2200, the last not before the first, at most 50 years, a known category (the
    /// rules of Parish.usp_AuditReport_Yearly, which answers no row otherwise).
    /// </summary>
    public class AuditReportQueryDTOValidator: AbstractValidator<AuditReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report filters.
        /// </summary>
        public AuditReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FromYear).InclusiveBetween(AuditReportLimits.MinYear, AuditReportLimits.MaxYear).WithMessage(ParishMessages.AuditReportFromYearInvalid);
            RuleFor(input => input.ToYear).InclusiveBetween(AuditReportLimits.MinYear, AuditReportLimits.MaxYear).WithMessage(ParishMessages.AuditReportToYearInvalid)
                .GreaterThanOrEqualTo(input => input.FromYear).WithMessage(ParishMessages.AuditReportToYearBeforeFromYear)
                .Must((input, toYear) => toYear - input.FromYear < AuditReportLimits.MaxYears).WithMessage(ParishMessages.AuditReportTooManyYears);
            RuleFor(input => input.Category).IsInEnum().WithMessage(ParishMessages.AuditReportCategoryInvalid);
        }
    }
}
