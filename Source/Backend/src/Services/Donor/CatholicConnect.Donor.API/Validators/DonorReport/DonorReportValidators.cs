namespace CatholicConnect.Donor.API.Validators.DonorReport
{
    /// <summary>
    /// FluentValidation validator for ReportQueryDTO, the paging and date rules every dated report list includes: the paging rules and an end
    /// date not before the start date (legacy "End Date can not be less than Start Date.", checked only in the browser).
    /// </summary>
    public class ReportQueryDTOValidator: AbstractValidator<ReportQueryDTO>
    {
        /// <summary>
        /// Declares the shared rules of a dated report query.
        /// </summary>
        public ReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DateTo).NotBeforeReportStart(input => input.DateFrom);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorReportQueryDTO (the Donor List and its export): the shared report rules, a sortBy of the list, a
    /// positive state, a donor status of 0 or 1, and ranges from 0 with the lower bound not above the upper one (association 0 to 100).
    /// </summary>
    public class DonorReportQueryDTOValidator: AbstractValidator<DonorReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Donor List query.
        /// </summary>
        public DonorReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ReportQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sort => string.IsNullOrEmpty(sort) || ReportLimits.DonorListSorts.Contains(sort)).WithMessage(DonorMessages.ReportSortInvalid);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DonorMessages.StateInvalid).When(input => input.StateId.HasValue);
            RuleFor(input => input.DonorStatus).Must(status => status is ReportLimits.DonorStatusActive or ReportLimits.DonorStatusInactive).WithMessage(DonorMessages.ReportDonorStatusInvalid).When(input => input.DonorStatus.HasValue);
            RuleFor(input => input.EventsFrom).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.EventsFrom.HasValue);
            RuleFor(input => input.EventsTo).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.ReportRangeInvalid).GreaterThanOrEqualTo(input => input.EventsFrom!.Value).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.EventsTo.HasValue && input.EventsFrom.HasValue);
            RuleFor(input => input.EventsTo).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.EventsTo.HasValue && !input.EventsFrom.HasValue);
            RuleFor(input => input.AmountFrom).GreaterThanOrEqualTo(0m).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.AmountFrom.HasValue);
            RuleFor(input => input.AmountTo).GreaterThanOrEqualTo(0m).WithMessage(DonorMessages.ReportRangeInvalid).GreaterThanOrEqualTo(input => input.AmountFrom!.Value).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.AmountTo.HasValue && input.AmountFrom.HasValue);
            RuleFor(input => input.AmountTo).GreaterThanOrEqualTo(0m).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.AmountTo.HasValue && !input.AmountFrom.HasValue);
            RuleFor(input => input.AssociationYears).InclusiveBetween(0, ReportLimits.AssociationYearsMax).WithMessage(DonorMessages.ReportRangeInvalid).When(input => input.AssociationYears.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for TopDonorQueryDTO (the Top Donor List and its export): the paging rules and a sortBy of the list.
    /// </summary>
    public class TopDonorQueryDTOValidator: AbstractValidator<TopDonorQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Top Donor List query.
        /// </summary>
        public TopDonorQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sort => string.IsNullOrEmpty(sort) || ReportLimits.TopDonorSorts.Contains(sort)).WithMessage(DonorMessages.ReportSortInvalid);
        }
    }
}
