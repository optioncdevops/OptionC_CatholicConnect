namespace CatholicConnect.Event.API.Validators.Sponsor
{
    /// <summary>
    /// FluentValidation validator for SponsorDTO (add and update): the name (1 to 100 characters, without &lt; or &gt;), the type of sponsorship (1 Title, 2 Associate),
    /// the type of donation (1 Amount, 2 In Kind Gifts) and the fields of that type: an amount above 0 and at most 9,999,999.99, or an item name (1 to 150) and an
    /// item count (1 to 99,999,999). The fields of the other type are not checked (the procedure stores them empty).
    /// </summary>
    public class SponsorDTOValidator: AbstractValidator<SponsorDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SponsorDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(EventMessages.SponsorNameRequired).Must(name => name.Trim().Length <= SponsorLimits.NameMaxLength).WithMessage(EventMessages.SponsorNameTooLong).Matches(SponsorLimits.NamePattern).WithMessage(EventMessages.SponsorNameInvalid);
            RuleFor(input => input.SponsorshipType).InclusiveBetween(SponsorLimits.SponsorshipTitle, SponsorLimits.SponsorshipAssociate).WithMessage(EventMessages.SponsorshipTypeInvalid);
            RuleFor(input => input.DonationType).InclusiveBetween(SponsorLimits.DonationAmount, SponsorLimits.DonationInKind).WithMessage(EventMessages.SponsorDonationTypeInvalid);
            RuleFor(input => input.Amount).NotNull().WithMessage(EventMessages.SponsorAmountInvalid).GreaterThan(0).WithMessage(EventMessages.SponsorAmountInvalid).LessThanOrEqualTo(SponsorLimits.AmountMax).WithMessage(EventMessages.SponsorAmountInvalid).When(input => input.DonationType == SponsorLimits.DonationAmount);
            RuleFor(input => input.ItemName).NotEmpty().WithMessage(EventMessages.SponsorItemNameRequired).Must(name => name is not null && name.Trim().Length <= SponsorLimits.ItemNameMaxLength).WithMessage(EventMessages.SponsorItemNameTooLong).When(input => input.DonationType == SponsorLimits.DonationInKind);
            RuleFor(input => input.ItemCount).NotNull().WithMessage(EventMessages.SponsorItemCountInvalid).InclusiveBetween(SponsorLimits.ItemCountMin, SponsorLimits.ItemCountMax).WithMessage(EventMessages.SponsorItemCountInvalid).When(input => input.DonationType == SponsorLimits.DonationInKind);
        }
    }
}
