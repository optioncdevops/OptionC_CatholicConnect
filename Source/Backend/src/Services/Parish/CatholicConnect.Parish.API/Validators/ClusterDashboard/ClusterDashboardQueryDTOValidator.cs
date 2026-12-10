namespace CatholicConnect.Parish.API.Validators.ClusterDashboard
{
    /// <summary>
    /// FluentValidation validator for ClusterDashboardQueryDTO: both dates are required, the period runs forward and is at most ClusterDashboardLimits.MaxPeriodDays long,
    /// and a parish filter is a positive identifier. Whether the parish is of the cluster is the procedure's (an outside parish selects nothing).
    /// </summary>
    public class ClusterDashboardQueryDTOValidator: AbstractValidator<ClusterDashboardQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Cluster Dashboard query.
        /// </summary>
        public ClusterDashboardQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(query => query.FilterParishId).GreaterThan(0).WithMessage(ParishMessages.ClusterDashboardParishInvalid).When(query => query.FilterParishId is not null);
            RuleFor(query => query.DateFrom).NotNull().WithMessage(ParishMessages.ClusterDashboardDateFromRequired);
            RuleFor(query => query.DateTo).NotNull().WithMessage(ParishMessages.ClusterDashboardDateToRequired);
            RuleFor(query => query.DateTo).GreaterThanOrEqualTo(query => query.DateFrom!.Value).WithMessage(ParishMessages.ClusterDashboardDateRangeInvalid).When(query => query.DateFrom is not null && query.DateTo is not null);
            RuleFor(query => query.DateTo).LessThanOrEqualTo(query => query.DateFrom!.Value.AddDays(ClusterDashboardLimits.MaxPeriodDays)).WithMessage(ParishMessages.ClusterDashboardDateRangeTooLong).When(query => query.DateFrom is not null && query.DateTo is not null);
        }
    }
}
