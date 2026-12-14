namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for LiturgicalDayQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class LiturgicalDayQueryDTOValidator: AbstractValidator<LiturgicalDayQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public LiturgicalDayQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByDate or PrayerContentLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for LiturgicalDayBaseDTO: the date and the title required and every text within its column.
    /// </summary>
    public class LiturgicalDayBaseDTOValidator: AbstractValidator<LiturgicalDayBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every liturgical day save.
        /// </summary>
        public LiturgicalDayBaseDTOValidator()
        {
            RuleFor(input => input.DayDate).NotNull().WithMessage(ParishMessages.ContentDateRequired);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.TitleMaxLength).WithMessage(ParishMessages.ContentTitleTooLong);
            RuleFor(input => input.ShortName).MaximumLength(PrayerContentLimits.ShortNameMaxLength).WithMessage(ParishMessages.LiturgicalShortNameTooLong);
            RuleFor(input => input.Season).MaximumLength(PrayerContentLimits.SeasonMaxLength).WithMessage(ParishMessages.LiturgicalSeasonTooLong);
            RuleFor(input => input.Colour).MaximumLength(PrayerContentLimits.ColourMaxLength).WithMessage(ParishMessages.LiturgicalColourTooLong);
            RuleFor(input => input.Quote).MaximumLength(PrayerContentLimits.QuoteMaxLength).WithMessage(ParishMessages.LiturgicalQuoteTooLong);
            RuleFor(input => input.QuoteSource).MaximumLength(PrayerContentLimits.QuoteSourceMaxLength).WithMessage(ParishMessages.LiturgicalQuoteSourceTooLong);
            RuleFor(input => input.Details).MaximumLength(PrayerContentLimits.DetailsMaxLength).WithMessage(ParishMessages.LiturgicalDetailsTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for LiturgicalDayDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class LiturgicalDayDTOValidator: AbstractValidator<LiturgicalDayDTO>
    {
        /// <summary>
        /// Declares the rules of the liturgical day save.
        /// </summary>
        public LiturgicalDayDTOValidator()
        {
            Include(new LiturgicalDayBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.LiturgicalDayNotFound);
        }
    }
}
