namespace CatholicConnect.Event.API.Validators.Donation
{
    /// <summary>
    /// FluentValidation validator for DonationDTO (add and update, decision P8-4): the donor name (1 to 100 characters), the payment type (a positive identifier; whether it
    /// is a Payment Type of the parish is a business rule of the procedure), the amount (0.01 to 99,999,999.99 with at most two decimals) and the donation date (a
    /// yyyy-MM-dd date; whether it is after today in the event's time zone is a business rule of the procedure).
    /// </summary>
    public class DonationDTOValidator: AbstractValidator<DonationDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public DonationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(EventMessages.DonationNameRequired).Must(name => name.Trim().Length <= DonationLimits.NameMaxLength).WithMessage(EventMessages.DonationNameRequired);
            RuleFor(input => input.PaymentTypeId).GreaterThan(0).WithMessage(EventMessages.DonationPaymentTypeRequired);
            RuleFor(input => input.Amount).InclusiveBetween(DonationLimits.AmountMin, DonationLimits.AmountMax).WithMessage(EventMessages.DonationAmountInvalid).PrecisionScale(18, DonationLimits.AmountScale, true).WithMessage(EventMessages.DonationAmountInvalid);
            RuleFor(input => input.DonationDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.DonationDateInvalid);
        }
    }
}
