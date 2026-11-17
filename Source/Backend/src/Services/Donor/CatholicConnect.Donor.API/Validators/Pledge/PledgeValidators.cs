namespace CatholicConnect.Donor.API.Validators.Pledge
{
    /// <summary>
    /// FluentValidation validator for PledgeQueryDTO (the Pledges tab): the paging rules, a positive event filter and the donor type 1 or 2.
    /// </summary>
    public class PledgeQueryDTOValidator: AbstractValidator<PledgeQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a pledges query.
        /// </summary>
        public PledgeQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventFilterInvalid).When(input => input.EventId.HasValue);
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PledgeStatusQueryDTO (the Pledge Status tab): the paging rules and a positive event filter.
    /// </summary>
    public class PledgeStatusQueryDTOValidator: AbstractValidator<PledgeStatusQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a pledge status query.
        /// </summary>
        public PledgeStatusQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventFilterInvalid).When(input => input.EventId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for PledgeConfirmationQueryDTO (the Confirm Donation page): the donor, the event and the donor type.
    /// </summary>
    public class PledgeConfirmationQueryDTOValidator: AbstractValidator<PledgeConfirmationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a confirmation query.
        /// </summary>
        public PledgeConfirmationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventRequired);
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PledgeConfirmDTO (Confirm): the event and 1 to 50 rows with a pledge at most once (the legacy sent parallel
    /// CSV lists and checked nothing on the server, defects 10 and 27).
    /// </summary>
    public class PledgeConfirmDTOValidator: AbstractValidator<PledgeConfirmDTO>
    {
        /// <summary>
        /// Declares the rules of a confirmation.
        /// </summary>
        public PledgeConfirmDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventRequired);
            RuleFor(input => input.Lines).NotNull().WithMessage(DonorMessages.ReceiptLinesRequired).Must(lines => lines.Count > 0).WithMessage(DonorMessages.ReceiptLinesRequired).Must(lines => lines.Count <= DonationLimits.LinesMax).WithMessage(DonorMessages.ReceiptLinesTooMany).Must(lines => lines.Select(line => line.CommitmentId).Distinct().Count() == lines.Count).WithMessage(DonorMessages.ReceiptLinesDuplicate);
            RuleForEach(input => input.Lines).SetValidator(new ReceiptLineDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ReceiptLineDTO: the pledge, a received quantity of 1 to 9,999, an estimate of 0.00 to 99,999,999.99 with
    /// two decimals and the receiver.
    /// </summary>
    public class ReceiptLineDTOValidator: AbstractValidator<ReceiptLineDTO>
    {
        /// <summary>
        /// Declares the rules of one received row.
        /// </summary>
        public ReceiptLineDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(line => line.CommitmentId).GreaterThan(0).WithMessage(DonorMessages.PledgeInvalid);
            RuleFor(line => line.Quantity).InclusiveBetween(DonationLimits.QuantityMin, DonationLimits.QuantityMax).WithMessage(DonorMessages.QuantityRange);
            RuleFor(line => line.EstimatedAmount).InclusiveBetween(DonationLimits.EstimateMin, DonationLimits.AmountMax).WithMessage(DonorMessages.EstimateRange).Must(amount => decimal.Round(amount, DonationLimits.MoneyDecimals) == amount).WithMessage(DonorMessages.AmountDecimals);
            RuleFor(line => line.ReceivedBy).GreaterThan(0).WithMessage(DonorMessages.ReceivedByRequired);
        }
    }
}
