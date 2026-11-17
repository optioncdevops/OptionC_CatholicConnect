namespace CatholicConnect.Donor.API.Validators.Commitment
{
    /// <summary>
    /// FluentValidation validator for CommitmentQueryDTO (My Commitments): the paging rules.
    /// </summary>
    public class CommitmentQueryDTOValidator: AbstractValidator<CommitmentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a My Commitments query.
        /// </summary>
        public CommitmentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PledgeSaveDTO (Save Commitment): the event, the donor type 1 or 2, the group of a group pledge, 1 to 50 lines
    /// with an item at most once (the legacy checked nothing on the server, defect 12).
    /// </summary>
    public class PledgeSaveDTOValidator: AbstractValidator<PledgeSaveDTO>
    {
        /// <summary>
        /// Declares the rules of a pledge save.
        /// </summary>
        public PledgeSaveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventRequired);
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
            RuleFor(input => input.GroupId).NotNull().WithMessage(DonorMessages.GroupRequired).GreaterThan(0).WithMessage(DonorMessages.GroupRequired).When(input => input.DonorTypeId == DonationLimits.DonorTypeGroup);
            RuleFor(input => input.Lines).NotNull().WithMessage(DonorMessages.PledgeLinesRequired).Must(lines => lines.Count > 0).WithMessage(DonorMessages.PledgeLinesRequired).Must(lines => lines.Count <= DonationLimits.LinesMax).WithMessage(DonorMessages.PledgeLinesTooMany).Must(lines => lines.Select(line => line.ItemId).Distinct().Count() == lines.Count).WithMessage(DonorMessages.PledgeLinesDuplicate);
            RuleForEach(input => input.Lines).SetValidator(new PledgeLineDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PledgeLineDTO: the item, a quantity of 0 (removes the open pledge) to 9,999, and for a quantity above 0 a
    /// date that is not before today (the legacy picker allowed future dates only).
    /// </summary>
    public class PledgeLineDTOValidator: AbstractValidator<PledgeLineDTO>
    {
        /// <summary>
        /// Declares the rules of one pledge line.
        /// </summary>
        public PledgeLineDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(line => line.ItemId).GreaterThan(0).WithMessage(DonorMessages.ItemInvalid);
            RuleFor(line => line.Quantity).InclusiveBetween(PledgeLimits.PledgeQuantityMin, DonationLimits.QuantityMax).WithMessage(DonorMessages.PledgeQuantityRange);
            RuleFor(line => line.CommittedOn).NotNull().WithMessage(DonorMessages.CommittedDateRequired).Must(date => date!.Value.Date >= DateTime.Today).WithMessage(DonorMessages.CommittedDateInPast).When(line => line.Quantity > 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for CommitmentDeleteDTO (Delete of My Commitments): exactly one of a positive item pledge id and a positive
    /// money pledge id.
    /// </summary>
    public class CommitmentDeleteDTOValidator: AbstractValidator<CommitmentDeleteDTO>
    {
        /// <summary>
        /// Declares the rules of a delete.
        /// </summary>
        public CommitmentDeleteDTOValidator()
        {
            RuleFor(input => input).Must(input => (input.CommitmentId is > 0) ^ (input.DonationId is > 0) && (input.CommitmentId is null || input.DonationId is null)).WithMessage(DonorMessages.PledgeDeleteTarget).OverridePropertyName(nameof(CommitmentDeleteDTO.CommitmentId));
        }
    }
}
