namespace CatholicConnect.Donor.API.Validators.DonationReport
{
    /// <summary>
    /// FluentValidation validator for DonationReportQueryDTO, the rules every donation report includes: the paging rules, an end date not before
    /// the start date (the shared rule of ReportRuleExtensions) and a tab of 1 (Cash / Online Transfers) or 2 (Gifts).
    /// </summary>
    public class DonationReportQueryDTOValidator: AbstractValidator<DonationReportQueryDTO>
    {
        /// <summary>
        /// Declares the shared rules of a donation report query.
        /// </summary>
        public DonationReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DateTo).NotBeforeReportStart(input => input.DateFrom);
            RuleFor(input => input.Kind).Must(kind => kind is ReportLimits.KindCash or ReportLimits.KindGift).WithMessage(DonorMessages.DonationTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventBasedReportQueryDTO: the donation report rules, a donor type of 1 or 2 (the shared rule), a positive
    /// event and a shown event status of 1 to 4 when given. The order is fixed; a sortBy is accepted and ignored.
    /// </summary>
    public class EventBasedReportQueryDTOValidator: AbstractValidator<EventBasedReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Event Based query.
        /// </summary>
        public EventBasedReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DonationReportQueryDTOValidator());
            RuleFor(input => input.DonorTypeId).MustBeReportDonorType();
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventFilterInvalid).When(input => input.EventId.HasValue);
            RuleFor(input => input.EventStatusId).InclusiveBetween(EventLimits.StatusMin, EventLimits.StatusMax).WithMessage(DonorMessages.ReportEventStatusInvalid).When(input => input.EventStatusId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationBasedReportQueryDTO: the donation report rules, a donor type of 1 or 2 (the shared rule) and a
    /// positive category when given. The order is fixed; a sortBy is accepted and ignored.
    /// </summary>
    public class OrganizationBasedReportQueryDTOValidator: AbstractValidator<OrganizationBasedReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Organization Based query.
        /// </summary>
        public OrganizationBasedReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DonationReportQueryDTOValidator());
            RuleFor(input => input.DonorTypeId).MustBeReportDonorType();
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DonorMessages.ReportCategoryInvalid).When(input => input.CategoryId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyReportQueryDTO: the donation report rules, a sortBy of the list and a family group.
    /// </summary>
    public class FamilyReportQueryDTOValidator: AbstractValidator<FamilyReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Donation By Family query.
        /// </summary>
        public FamilyReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DonationReportQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sort => string.IsNullOrEmpty(sort) || ReportLimits.FamilySorts.Contains(sort)).WithMessage(DonorMessages.ReportSortInvalid);
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.ReportFamilyGroupRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for IndividualReportQueryDTO: the donation report rules, a sortBy of the list and a donor.
    /// </summary>
    public class IndividualReportQueryDTOValidator: AbstractValidator<IndividualReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Donation By Individuals query.
        /// </summary>
        public IndividualReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DonationReportQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sort => string.IsNullOrEmpty(sort) || ReportLimits.IndividualSorts.Contains(sort)).WithMessage(DonorMessages.ReportSortInvalid);
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.ReportDonorRequired);
        }
    }
}
