namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ParishDailyReadingQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class ParishDailyReadingQueryDTOValidator: AbstractValidator<ParishDailyReadingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishDailyReadingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByDate or PrayerContentLimits.SortByKind or PrayerContentLimits.SortByReference).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishDailyReadingBaseDTO: the date required, a kind of 1 to 5, the reference required and every text within its column.
    /// </summary>
    public class ParishDailyReadingBaseDTOValidator: AbstractValidator<ParishDailyReadingBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every reading save.
        /// </summary>
        public ParishDailyReadingBaseDTOValidator()
        {
            RuleFor(input => input.ReadingDate).NotNull().WithMessage(ParishMessages.ContentDateRequired);
            RuleFor(input => input.Kind).InclusiveBetween(1, PrayerContentLimits.ReadingKindMax).WithMessage(ParishMessages.ReadingKindInvalid);
            RuleFor(input => input.Reference).NotEmpty().WithMessage(ParishMessages.ContentReferenceRequired).MaximumLength(PrayerContentLimits.ReferenceMaxLength).WithMessage(ParishMessages.ContentReferenceTooLong);
            RuleFor(input => input.Summary).MaximumLength(PrayerContentLimits.SummaryMaxLength).WithMessage(ParishMessages.ContentSummaryTooLong);
            RuleFor(input => input.Text).MaximumLength(PrayerContentLimits.ReadingTextMaxLength).WithMessage(ParishMessages.ReadingTextTooLong);
            RuleFor(input => input.TextNote).MaximumLength(PrayerContentLimits.TextNoteMaxLength).WithMessage(ParishMessages.ReadingTextNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishDailyReadingDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class ParishDailyReadingDTOValidator: AbstractValidator<ParishDailyReadingDTO>
    {
        /// <summary>
        /// Declares the rules of the reading save.
        /// </summary>
        public ParishDailyReadingDTOValidator()
        {
            Include(new ParishDailyReadingBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.ParishDailyReadingNotFound);
        }
    }
}
