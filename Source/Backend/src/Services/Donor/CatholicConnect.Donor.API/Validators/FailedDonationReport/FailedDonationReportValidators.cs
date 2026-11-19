namespace CatholicConnect.Donor.API.Validators.FailedDonationReport
{
    /// <summary>
    /// FluentValidation validator for FailedDonationReportQueryDTO (the Admin Failed Donations report and its export): the shared report rules,
    /// a sortBy of the list and a tab of 1 (Online Donations) or 2 (Check Donations).
    /// </summary>
    public class FailedDonationReportQueryDTOValidator: AbstractValidator<FailedDonationReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Failed Donations query.
        /// </summary>
        public FailedDonationReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ReportQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sort => string.IsNullOrEmpty(sort) || ReportLimits.FailedSorts.Contains(sort)).WithMessage(DonorMessages.ReportSortInvalid);
            RuleFor(input => input.ListKind).Must(kind => kind is ReportLimits.ListOnline or ReportLimits.ListCheque).WithMessage(DonorMessages.FailedListInvalid);
        }
    }
}
