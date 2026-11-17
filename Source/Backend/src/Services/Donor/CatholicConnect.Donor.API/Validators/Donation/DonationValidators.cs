namespace CatholicConnect.Donor.API.Validators.Donation
{
    /// <summary>
    /// FluentValidation validator for DonationQueryDTO (the Donation Details lists): the paging rules, the donor type 1 or 2, a positive donor
    /// or group filter, an event filter of 0 (organisation donations) or above, the shown status 1 to 4 and a date range in order.
    /// </summary>
    public class DonationQueryDTOValidator: AbstractValidator<DonationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a donation list query.
        /// </summary>
        public DonationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
            RuleFor(input => input.DonatedBy).GreaterThan(0).WithMessage(DonorMessages.DonatedByInvalid).When(input => input.DonatedBy.HasValue);
            RuleFor(input => input.EventId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.EventFilterInvalid).When(input => input.EventId.HasValue);
            RuleFor(input => input.EventStatusId).InclusiveBetween(EventLimits.StatusMin, EventLimits.StatusMax).WithMessage(DonorMessages.StatusInvalid).When(input => input.EventStatusId.HasValue);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DonorMessages.DateRangeInvalid).When(input => input.DateFrom.HasValue && input.DateTo.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonationHistoryQueryDTO (the Donation History dialog): the donor type, the donor, the group of a group row,
    /// an event of 0 (organisation donations) or above and a date range in order.
    /// </summary>
    public class DonationHistoryQueryDTOValidator: AbstractValidator<DonationHistoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a history query.
        /// </summary>
        public DonationHistoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            RuleFor(input => input.GroupId).NotNull().WithMessage(DonorMessages.GroupRequired).GreaterThan(0).WithMessage(DonorMessages.GroupRequired).When(input => input.DonorTypeId == DonationLimits.DonorTypeGroup);
            RuleFor(input => input.EventId).GreaterThanOrEqualTo(0).WithMessage(DonorMessages.EventFilterInvalid);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DonorMessages.DateRangeInvalid).When(input => input.DateFrom.HasValue && input.DateTo.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChequeStatusDTO (approve / reject): the cheque, and on a reject a reason of 1 to 500 characters (the legacy
    /// required the reason in the browser only, defect 6).
    /// </summary>
    public class ChequeStatusDTOValidator: AbstractValidator<ChequeStatusDTO>
    {
        /// <summary>
        /// Declares the rules of a cheque status change.
        /// </summary>
        public ChequeStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ChequeId).GreaterThan(0).WithMessage(DonorMessages.ChequeRequired);
            RuleFor(input => input.Reason).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.ReasonRequired).Must(text => text!.Trim().Length <= DonationLimits.ReasonMaxLength).WithMessage(DonorMessages.ReasonTooLong).When(input => !input.Approve);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorDonationQueryDTO (the single donor view): the paging rules and the donor.
    /// </summary>
    public class DonorDonationQueryDTOValidator: AbstractValidator<DonorDonationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a single donor query.
        /// </summary>
        public DonorDonationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupDonationQueryDTO (the group donations dialog): the paging rules and the group.
    /// </summary>
    public class GroupDonationQueryDTOValidator: AbstractValidator<GroupDonationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a group donations query.
        /// </summary>
        public GroupDonationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
        }
    }
}
