namespace CatholicConnect.Diocese.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for ReportQueryDTO (the directory tabs, the institutes and the institutions): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class ReportQueryDTOValidator: AbstractValidator<ReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report list query.
        /// </summary>
        public ReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for InstituteMemberReportQueryDTO: the shared paging, search and sort rules, and an institute filter that, when given, is an identifier above zero.
    /// </summary>
    public class InstituteMemberReportQueryDTOValidator: AbstractValidator<InstituteMemberReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the institute members query.
        /// </summary>
        public InstituteMemberReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.InstituteId).GreaterThan(0).When(input => input.InstituteId is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PastorTransferReportQueryDTO: the shared paging, search and sort rules, a parish filter that, when given, is an identifier above zero, and the date range:
    /// both dates or neither, the end not before the start.
    /// </summary>
    public class PastorTransferReportQueryDTOValidator: AbstractValidator<PastorTransferReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the pastor transfer report query.
        /// </summary>
        public PastorTransferReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ParishId).GreaterThan(0).When(input => input.ParishId is not null).WithMessage(DioceseMessages.ReportFilterInvalid);
            RuleFor(input => input.ToDate).NotNull().When(input => input.FromDate is not null).WithMessage(DioceseMessages.ReportRangeIncomplete);
            RuleFor(input => input.FromDate).NotNull().When(input => input.ToDate is not null).WithMessage(DioceseMessages.ReportRangeIncomplete);
            RuleFor(input => input.ToDate).Must((input, toDate) => toDate is null || input.FromDate is null || toDate.Value.Date >= input.FromDate.Value.Date).WithMessage(DioceseMessages.ReportRangeInverted);
        }
    }
}
