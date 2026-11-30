namespace CatholicConnect.Parish.API.Validators.StoreSaleSetting
{
    /// <summary>
    /// FluentValidation validator for StoreSalesSettingDTO: a tax rate and a staff discount limit from 0 to 100, a receipt prefix of 1 to 10 letters or digits, a receipt footer
    /// within its column and a return period of 0 to 3650 days or none.
    /// </summary>
    public class StoreSalesSettingDTOValidator: AbstractValidator<StoreSalesSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the Sales Settings page.
        /// </summary>
        public StoreSalesSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.TaxRate).InclusiveBetween(0m, StoreLimits.PercentMax).WithMessage(ParishMessages.StoreTaxRateInvalid);
            RuleFor(input => input.ReceiptPrefix).NotEmpty().WithMessage(ParishMessages.StoreReceiptPrefixInvalid)
                .MaximumLength(StoreLimits.ReceiptPrefixMaxLength).WithMessage(ParishMessages.StoreReceiptPrefixInvalid)
                .Must(prefix => prefix.All(char.IsAsciiLetterOrDigit)).WithMessage(ParishMessages.StoreReceiptPrefixInvalid);
            RuleFor(input => input.ReceiptFooter).MaximumLength(StoreLimits.ReceiptFooterMaxLength).WithMessage(ParishMessages.StoreReceiptFooterTooLong);
            RuleFor(input => input.ReturnPeriodDays).InclusiveBetween(0, StoreLimits.ReturnPeriodDaysMax).WithMessage(ParishMessages.StoreReturnPeriodInvalid).When(input => input.ReturnPeriodDays is not null);
            RuleFor(input => input.StaffMaxDiscountPercent).InclusiveBetween(0m, StoreLimits.PercentMax).WithMessage(ParishMessages.StoreStaffDiscountInvalid);
        }
    }
}
