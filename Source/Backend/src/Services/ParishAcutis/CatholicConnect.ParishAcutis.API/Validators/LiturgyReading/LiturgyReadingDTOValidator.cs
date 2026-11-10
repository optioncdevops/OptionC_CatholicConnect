namespace CatholicConnect.ParishAcutis.API.Validators.LiturgyReading
{
    /// <summary>
    /// FluentValidation validator for LiturgyReadingDTO (add), the rules of the legacy add reading page with its defects fixed (decisions D-C6 to D-C8): the date is required
    /// and may be any day of the years 1900 to 2100 (a future date included; the legacy refused one), the title is required, at most 500 characters and free text (digits and
    /// punctuation allowed; the legacy accepted letters only and 50 characters), the first reading, the alleluia and the gospel are required and the psalms, second reading,
    /// day of special and notes are optional, each text at most 20,000 characters (the legacy allowed 500). Line breaks are part of the text and are kept. Whether the date is
    /// already taken is a business rule of the procedure.
    /// </summary>
    public class LiturgyReadingDTOValidator: AbstractValidator<LiturgyReadingDTO>
    {
        /// <summary>
        /// Declares the rules of the reading form.
        /// </summary>
        public LiturgyReadingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.LiturgyDate).NotNull().WithMessage(ParishAcutisMessages.ReadingDateRequired).Must(date => date is { Year: >= LiturgyReadingLimits.MinYear and <= LiturgyReadingLimits.MaxYear }).WithMessage(ParishAcutisMessages.ReadingDateOutOfRange);
            RuleFor(input => input.LiturgyTitle).NotEmpty().WithMessage(ParishAcutisMessages.ReadingTitleRequired).MaximumLength(LiturgyReadingLimits.TitleMaxLength).WithMessage(ParishAcutisMessages.ReadingTitleTooLong);
            RuleFor(input => input.FirstReading).NotEmpty().WithMessage(ParishAcutisMessages.ReadingFirstReadingRequired).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingFirstReadingTooLong);
            RuleFor(input => input.Psalms).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingPsalmsTooLong);
            RuleFor(input => input.SecondReading).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingSecondReadingTooLong);
            RuleFor(input => input.Alleluia).NotEmpty().WithMessage(ParishAcutisMessages.ReadingAlleluiaRequired).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingAlleluiaTooLong);
            RuleFor(input => input.Gospel).NotEmpty().WithMessage(ParishAcutisMessages.ReadingGospelRequired).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingGospelTooLong);
            RuleFor(input => input.DayOfSpecial).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingDayOfSpecialTooLong);
            RuleFor(input => input.Notes).MaximumLength(LiturgyReadingLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ReadingNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for LiturgyReadingUpdateDTO (update): the rules of the add form and the identifier of the reading to change.
    /// </summary>
    public class LiturgyReadingUpdateDTOValidator: AbstractValidator<LiturgyReadingUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public LiturgyReadingUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new LiturgyReadingDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.ReadingIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for LiturgyReadingQueryDTO: the shared paging, search and sort rules plus the optional date range (each given date in the years 1900 to 2100 and
    /// the last date not before the first).
    /// </summary>
    public class LiturgyReadingQueryDTOValidator: AbstractValidator<LiturgyReadingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the grid query.
        /// </summary>
        public LiturgyReadingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.FromDate).Must(date => date is { Year: >= LiturgyReadingLimits.MinYear and <= LiturgyReadingLimits.MaxYear }).WithMessage(ParishAcutisMessages.ReadingFromOutOfRange).When(input => input.FromDate is not null);
            RuleFor(input => input.ToDate).Must(date => date is { Year: >= LiturgyReadingLimits.MinYear and <= LiturgyReadingLimits.MaxYear }).WithMessage(ParishAcutisMessages.ReadingToOutOfRange).When(input => input.ToDate is not null);
            RuleFor(input => input.ToDate).Must((input, to) => to >= input.FromDate).WithMessage(ParishAcutisMessages.ReadingRangeInvalid).When(input => input.FromDate is not null && input.ToDate is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for LiturgyCalendarQueryDTO: both dates are required and in the years 1900 to 2100, the last date is not before the first, and the window covers
    /// at most 62 days (both ends included), so a calendar call can never read more than two months.
    /// </summary>
    public class LiturgyCalendarQueryDTOValidator: AbstractValidator<LiturgyCalendarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the calendar window.
        /// </summary>
        public LiturgyCalendarQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.From).NotNull().WithMessage(ParishAcutisMessages.ReadingFromRequired).Must(date => date is { Year: >= LiturgyReadingLimits.MinYear and <= LiturgyReadingLimits.MaxYear }).WithMessage(ParishAcutisMessages.ReadingFromOutOfRange);
            RuleFor(input => input.To).NotNull().WithMessage(ParishAcutisMessages.ReadingToRequired).Must(date => date is { Year: >= LiturgyReadingLimits.MinYear and <= LiturgyReadingLimits.MaxYear }).WithMessage(ParishAcutisMessages.ReadingToOutOfRange);
            RuleFor(input => input.To).Must((input, to) => to >= input.From).WithMessage(ParishAcutisMessages.ReadingRangeInvalid).When(input => input.From is not null && input.To is not null);
            RuleFor(input => input.To).Must((input, to) => to is { } last && input.From is { } first && last.DayNumber - first.DayNumber < LiturgyReadingLimits.CalendarMaxDays).WithMessage(ParishAcutisMessages.ReadingWindowTooLong).When(input => input.From is not null && input.To is not null);
        }
    }
}
