namespace CatholicConnect.Diocese.API.Validators.CongregationPortal
{
    /// <summary>
    /// FluentValidation validator for PortalSummaryQueryDTO (PortalReport/GetSummary): the rules of the Diocese summary query, and no congregation type (the token's congregation is
    /// fixed; a type is refused, not ignored).
    /// </summary>
    public class PortalSummaryQueryDTOValidator: AbstractValidator<PortalSummaryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the portal summary query.
        /// </summary>
        public PortalSummaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationSummaryQueryDTOValidator());
            RuleFor(input => input.CongregationType).Null().WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalAwayQueryDTO (PortalReport/GetAwayMembers): the rules of the Diocese away members query, and no congregation type.
    /// </summary>
    public class PortalAwayQueryDTOValidator: AbstractValidator<PortalAwayQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the portal away members query.
        /// </summary>
        public PortalAwayQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationAwayQueryDTOValidator());
            RuleFor(input => input.CongregationType).Null().WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PortalAssignmentEndingQueryDTO (PortalReport/GetAssignmentsEnding): the rules of the Diocese assignments ending query (window 1 to 365 days),
    /// and no congregation type.
    /// </summary>
    public class PortalAssignmentEndingQueryDTOValidator: AbstractValidator<PortalAssignmentEndingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the portal assignments ending query.
        /// </summary>
        public PortalAssignmentEndingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationAssignmentEndingQueryDTOValidator());
            RuleFor(input => input.CongregationType).Null().WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }
}
