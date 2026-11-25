namespace CatholicConnect.Congregation.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for ReportSummaryQueryDTO (Report/GetSummary): the paging, search and sort rules (PagedQueryDTOValidator), a presence above zero and a presence
    /// status of 1 Present or 2 Withdrawn when given, and no congregation type (the token's congregation is fixed; a type is refused, not ignored). The same rules as the Diocese
    /// summary query; the query validators stay in each API because PagedQueryDTOValidator is in CatholicConnect.Core (the DPCommon rule).
    /// </summary>
    public class ReportSummaryQueryDTOValidator: AbstractValidator<ReportSummaryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the portal summary query.
        /// </summary>
        public ReportSummaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).Null().WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.PresenceId).GreaterThan(0).When(input => input.PresenceId is not null).WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.Status).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxStatus).When(input => input.Status is not null).WithMessage(CongregationMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ReportAwayQueryDTO (Report/GetAwayMembers): the paging rules, a presence above zero and a status of 1 Away Now or 2 Overdue when given, and no
    /// congregation type.
    /// </summary>
    public class ReportAwayQueryDTOValidator: AbstractValidator<ReportAwayQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the portal away members query.
        /// </summary>
        public ReportAwayQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).Null().WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.PresenceId).GreaterThan(0).When(input => input.PresenceId is not null).WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.Status).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxStatus).When(input => input.Status is not null).WithMessage(CongregationMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ReportAssignmentEndingQueryDTO (Report/GetAssignmentsEnding): the paging rules, a presence above zero and a status of 1 Ending Soon or 2 Overdue
    /// when given, a window of 1 to 365 days, and no congregation type.
    /// </summary>
    public class ReportAssignmentEndingQueryDTOValidator: AbstractValidator<ReportAssignmentEndingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the portal assignments ending query.
        /// </summary>
        public ReportAssignmentEndingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).Null().WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.PresenceId).GreaterThan(0).When(input => input.PresenceId is not null).WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.Status).InclusiveBetween((byte)1, (byte)CongregationReportLimits.MaxStatus).When(input => input.Status is not null).WithMessage(CongregationMessages.ReportFilterInvalid);
            RuleFor(input => input.Days).InclusiveBetween(CongregationReportLimits.MinDays, CongregationReportLimits.MaxDays).WithMessage(CongregationMessages.ReportDaysOutOfRange);
        }
    }
}
