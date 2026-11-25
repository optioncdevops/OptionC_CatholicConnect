namespace CatholicConnect.Diocese.API.Validators.CongregationReport
{
    /// <summary>
    /// FluentValidation validator for CongregationReportQueryDTO, the rules every congregation report query shares: the paging, search and sort rules (PagedQueryDTOValidator), a type
    /// of 1 Men or 2 Women when given and a presence above zero when given. Included by the validator of each report query.
    /// </summary>
    public class CongregationReportQueryDTOValidator: AbstractValidator<CongregationReportQueryDTO>
    {
        /// <summary>
        /// Declares the shared rules of the congregation report queries.
        /// </summary>
        public CongregationReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxCongregationType).When(input => input.CongregationType is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
            RuleFor(input => input.PresenceId).GreaterThan(0).When(input => input.PresenceId is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationSummaryQueryDTO (CongregationReport/GetSummary): the shared rules and a presence status of 1 Present or 2 Withdrawn when given.
    /// </summary>
    public class CongregationSummaryQueryDTOValidator: AbstractValidator<CongregationSummaryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the summary query.
        /// </summary>
        public CongregationSummaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationReportQueryDTOValidator());
            RuleFor(input => input.Status).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxStatus).When(input => input.Status is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAwayQueryDTO (CongregationReport/GetAwayMembers): the shared rules and a status of 1 Away Now or 2 Overdue when given.
    /// </summary>
    public class CongregationAwayQueryDTOValidator: AbstractValidator<CongregationAwayQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the away members query.
        /// </summary>
        public CongregationAwayQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationReportQueryDTOValidator());
            RuleFor(input => input.Status).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxStatus).When(input => input.Status is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationAssignmentEndingQueryDTO (CongregationReport/GetAssignmentsEnding): the shared rules, a status of 1 Ending Soon or 2 Overdue when
    /// given, and a window of 1 to 365 days.
    /// </summary>
    public class CongregationAssignmentEndingQueryDTOValidator: AbstractValidator<CongregationAssignmentEndingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the assignments ending query.
        /// </summary>
        public CongregationAssignmentEndingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationReportQueryDTOValidator());
            RuleFor(input => input.Status).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxStatus).When(input => input.Status is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
            RuleFor(input => input.Days).InclusiveBetween(CongregationReportLimits.MinDays, CongregationReportLimits.MaxDays).WithMessage(DioceseMessages.ReportDaysOutOfRange);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationPlaceQueryDTO (CongregationReport/GetHouses and GetWorks): the shared rules (the active flag needs none).
    /// </summary>
    public class CongregationPlaceQueryDTOValidator: AbstractValidator<CongregationPlaceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the houses and works query.
        /// </summary>
        public CongregationPlaceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationReportQueryDTOValidator());
        }
    }
}
