namespace CatholicConnect.Parish.API.Validators.StoreSetting
{
    /// <summary>
    /// FluentValidation validator for StoreHourDTO: a weekday 1 to 7 and, for an open day, an opening time and a later closing time.
    /// </summary>
    public class StoreHourDTOValidator: AbstractValidator<StoreHourDTO>
    {
        /// <summary>
        /// Declares the rules of one weekday of the opening hours.
        /// </summary>
        public StoreHourDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DayOfWeek).InclusiveBetween(StoreLimits.DayOfWeekMin, StoreLimits.DayOfWeekMax).WithMessage(ParishMessages.StoreHoursDayInvalid);
            RuleFor(input => input.OpenTime).NotNull().WithMessage(ParishMessages.StoreHoursTimeRequired).When(input => input.IsOpen);
            RuleFor(input => input.CloseTime).NotNull().WithMessage(ParishMessages.StoreHoursTimeRequired).When(input => input.IsOpen);
            RuleFor(input => input.CloseTime).GreaterThan(input => input.OpenTime).WithMessage(ParishMessages.StoreHoursTimeOrder).When(input => input.IsOpen && input.OpenTime is not null && input.CloseTime is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreSettingDTO: the store name required and every text within its column, the map link an absolute https address, the contact
    /// e-mail an e-mail address, the notice not ending before it starts, the currency a three-letter code (required to show prices), Stale After Days 1 to 365, and the
    /// hours at most one entry for each weekday.
    /// </summary>
    public class StoreSettingDTOValidator: AbstractValidator<StoreSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the Store Settings form.
        /// </summary>
        public StoreSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.StoreName).NotEmpty().WithMessage(ParishMessages.StoreNameRequired).MaximumLength(StoreLimits.StoreNameMaxLength).WithMessage(ParishMessages.StoreNameTooLong);
            RuleFor(input => input.About).MaximumLength(StoreLimits.AboutMaxLength).WithMessage(ParishMessages.StoreAboutTooLong);
            RuleFor(input => input.Location).MaximumLength(StoreLimits.LocationMaxLength).WithMessage(ParishMessages.StoreLocationTooLong);
            RuleFor(input => input.MapLink).MaximumLength(StoreLimits.MapLinkMaxLength).WithMessage(ParishMessages.StoreMapLinkTooLong)
                .Must(link => Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps).WithMessage(ParishMessages.StoreMapLinkInvalid)
                .When(input => !string.IsNullOrEmpty(input.MapLink));
            RuleFor(input => input.ContactPhone).MaximumLength(StoreLimits.ContactPhoneMaxLength).WithMessage(ParishMessages.StorePhoneTooLong);
            RuleFor(input => input.ContactEmail).MaximumLength(StoreLimits.ContactEmailMaxLength).WithMessage(ParishMessages.StoreEmailTooLong)
                .EmailAddress().WithMessage(ParishMessages.StoreEmailInvalid)
                .When(input => !string.IsNullOrEmpty(input.ContactEmail));
            RuleFor(input => input.HoursNote).MaximumLength(StoreLimits.HoursNoteMaxLength).WithMessage(ParishMessages.StoreHoursNoteTooLong);
            RuleFor(input => input.NoticeText).MaximumLength(StoreLimits.NoticeTextMaxLength).WithMessage(ParishMessages.StoreNoticeTooLong);
            RuleFor(input => input.NoticeTo).GreaterThanOrEqualTo(input => input.NoticeFrom).WithMessage(ParishMessages.StoreNoticeToBeforeFrom).When(input => input.NoticeFrom is not null && input.NoticeTo is not null);
            RuleFor(input => input.Currency).NotEmpty().WithMessage(ParishMessages.StoreCurrencyRequired).When(input => input.ShowPrices);
            RuleFor(input => input.Currency).Length(StoreLimits.CurrencyLength).WithMessage(ParishMessages.StoreCurrencyInvalid)
                .Must(currency => currency is not null && currency.All(char.IsAsciiLetter)).WithMessage(ParishMessages.StoreCurrencyInvalid)
                .When(input => !string.IsNullOrEmpty(input.Currency));
            RuleFor(input => input.StaleAfterDays).InclusiveBetween(StoreLimits.StaleAfterDaysMin, StoreLimits.StaleAfterDaysMax).WithMessage(ParishMessages.StoreStaleAfterDaysInvalid);
            RuleFor(input => input.DefaultLowStock).InclusiveBetween(0, StoreLimits.LowStockLevelMax).WithMessage(ParishMessages.StoreLowStockLevelInvalid).When(input => input.DefaultLowStock is not null);
            RuleFor(input => input.Hours).Must(hours => hours.Count <= StoreLimits.DayOfWeekMax && hours.Select(hour => hour.DayOfWeek).Distinct().Count() == hours.Count).WithMessage(ParishMessages.StoreHoursDayInvalid);
            RuleForEach(input => input.Hours).SetValidator(new StoreHourDTOValidator());
        }
    }
}
