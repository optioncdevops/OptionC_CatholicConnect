namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ParishNovenaQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class ParishNovenaQueryDTOValidator: AbstractValidator<ParishNovenaQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishNovenaQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByStartDate or PrayerContentLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishNovenaBaseDTO: the title, both dates (the end not before the start and at most PrayerContentLimits.NovenaMaxSpanDays days later), the prayer required and the texts within their columns.
    /// </summary>
    public class ParishNovenaBaseDTOValidator: AbstractValidator<ParishNovenaBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every novena save.
        /// </summary>
        public ParishNovenaBaseDTOValidator()
        {
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.ShortTitleMaxLength).WithMessage(ParishMessages.ContentShortTitleTooLong);
            RuleFor(input => input.StartDate).NotNull().WithMessage(ParishMessages.ContentStartDateRequired);
            RuleFor(input => input.EndDate).NotNull().WithMessage(ParishMessages.ContentEndDateRequired);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(ParishMessages.ContentEndBeforeStart).When(input => input.StartDate is not null && input.EndDate is not null);
            RuleFor(input => input.EndDate).Must((input, end) => (end!.Value.Date - input.StartDate!.Value.Date).TotalDays <= PrayerContentLimits.NovenaMaxSpanDays).WithMessage(ParishMessages.NovenaTooLong)
                .When(input => input.StartDate is not null && input.EndDate is not null && input.EndDate >= input.StartDate);
            RuleFor(input => input.Prayer).NotEmpty().WithMessage(ParishMessages.NovenaPrayerRequired).MaximumLength(PrayerContentLimits.PrayerMaxLength).WithMessage(ParishMessages.NovenaPrayerTooLong);
            RuleFor(input => input.Note).MaximumLength(PrayerContentLimits.NoteMaxLength).WithMessage(ParishMessages.NovenaNoteTooLong);
            RuleFor(input => input.FeastNote).MaximumLength(PrayerContentLimits.FeastNoteMaxLength).WithMessage(ParishMessages.NovenaFeastNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishNovenaDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class ParishNovenaDTOValidator: AbstractValidator<ParishNovenaDTO>
    {
        /// <summary>
        /// Declares the rules of the novena save.
        /// </summary>
        public ParishNovenaDTOValidator()
        {
            Include(new ParishNovenaBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.ParishNovenaNotFound);
        }
    }
}
