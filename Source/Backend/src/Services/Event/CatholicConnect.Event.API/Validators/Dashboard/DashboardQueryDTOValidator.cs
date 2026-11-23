namespace CatholicConnect.Event.API.Validators.Dashboard
{
    /// <summary>
    /// FluentValidation validator for DashboardQueryDTO: the year and the month come together or not at all, the year is within the supported range and the month is 1 to 12.
    /// </summary>
    public class DashboardQueryDTOValidator: AbstractValidator<DashboardQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the dashboard request.
        /// </summary>
        public DashboardQueryDTOValidator()
        {
            RuleFor(input => input.Month).NotNull().WithMessage(EventMessages.DashboardPeriodIncomplete).When(input => input.Year.HasValue);
            RuleFor(input => input.Year).NotNull().WithMessage(EventMessages.DashboardPeriodIncomplete).When(input => input.Month.HasValue);
            RuleFor(input => input.Year).InclusiveBetween(DashboardLimits.YearMin, DashboardLimits.YearMax).WithMessage(EventMessages.DashboardYearInvalid).When(input => input.Year.HasValue);
            RuleFor(input => input.Month).InclusiveBetween(DashboardLimits.MonthMin, DashboardLimits.MonthMax).WithMessage(EventMessages.DashboardMonthInvalid).When(input => input.Month.HasValue);
        }
    }
}
