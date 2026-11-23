namespace CatholicConnect.Donor.API.Validators.GroupReport
{
    /// <summary>
    /// FluentValidation validator for GroupReportQueryDTO (the Donor Groups report and its export): the paging rules, a sortBy of the list and a
    /// positive group when given.
    /// </summary>
    public class GroupReportQueryDTOValidator: AbstractValidator<GroupReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Donor Groups query.
        /// </summary>
        public GroupReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sort => string.IsNullOrEmpty(sort) || ReportLimits.GroupSorts.Contains(sort)).WithMessage(DonorMessages.ReportSortInvalid);
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.ReportGroupInvalid).When(input => input.GroupId.HasValue);
        }
    }
}
