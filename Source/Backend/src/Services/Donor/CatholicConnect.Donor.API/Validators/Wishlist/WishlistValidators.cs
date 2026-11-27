namespace CatholicConnect.Donor.API.Validators.Wishlist
{
    /// <summary>
    /// FluentValidation validator for WishlistAddDTO: a positive event id. That the event is a fund-raising event of the caller's organisations
    /// is checked by the procedure.
    /// </summary>
    public class WishlistAddDTOValidator: AbstractValidator<WishlistAddDTO>
    {
        /// <summary>
        /// Declares the rule of a wishlist add.
        /// </summary>
        public WishlistAddDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.WishlistEventRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for WishlistKeyDTO: a positive wishlist row id. That the row is the caller's is checked by the procedure.
    /// </summary>
    public class WishlistKeyDTOValidator: AbstractValidator<WishlistKeyDTO>
    {
        /// <summary>
        /// Declares the rule of a wishlist remove.
        /// </summary>
        public WishlistKeyDTOValidator()
        {
            RuleFor(input => input.WishlistId).GreaterThan(0).WithMessage(DonorMessages.WishlistRowRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for WishlistQueryDTO (My Wishlist): the paging rules.
    /// </summary>
    public class WishlistQueryDTOValidator: AbstractValidator<WishlistQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the wishlist query.
        /// </summary>
        public WishlistQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for WishlistPayLineDTO, the server's rule set (the legacy parsed a float from a delimited string and only
    /// tested "above 0", defect 15): the event; the amount 1.00 to 999,999.99 with two decimals; Donate As individual or group with its group.
    /// That the event and the group are the caller's is checked by the service before anything is charged.
    /// </summary>
    public class WishlistPayLineDTOValidator: AbstractValidator<WishlistPayLineDTO>
    {
        /// <summary>
        /// Declares the rules of a payment row.
        /// </summary>
        public WishlistPayLineDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(line => line.EventId).GreaterThan(0).WithMessage(DonorMessages.WishlistEventRequired);
            RuleFor(line => line.Amount).InclusiveBetween(GivingLimits.AmountMin, GivingLimits.AmountMax).WithMessage(DonorMessages.GivingAmountRange).Must(amount => decimal.Round(amount, DonationLimits.MoneyDecimals) == amount).WithMessage(DonorMessages.AmountDecimals);
            RuleFor(line => line.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
            RuleFor(line => line.GroupId).NotNull().WithMessage(DonorMessages.GroupRequired).GreaterThan(0).WithMessage(DonorMessages.GroupRequired).When(line => line.DonorTypeId == DonationLimits.DonorTypeGroup);
        }
    }

    /// <summary>
    /// FluentValidation validator for WishlistPayDTO: 1 to 50 rows, an event once, every row valid.
    /// </summary>
    public class WishlistPayDTOValidator: AbstractValidator<WishlistPayDTO>
    {
        /// <summary>
        /// Declares the rules of a wishlist payment.
        /// </summary>
        public WishlistPayDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Lines).NotNull().WithMessage(DonorMessages.WishlistLinesRange).Must(lines => lines.Count is >= WishlistLimits.PayLinesMin and <= WishlistLimits.PayLinesMax).WithMessage(DonorMessages.WishlistLinesRange).Must(lines => lines.Select(line => line.EventId).Distinct().Count() == lines.Count).WithMessage(DonorMessages.WishlistEventTwice);
            RuleForEach(input => input.Lines).SetValidator(new WishlistPayLineDTOValidator());
        }
    }
}
