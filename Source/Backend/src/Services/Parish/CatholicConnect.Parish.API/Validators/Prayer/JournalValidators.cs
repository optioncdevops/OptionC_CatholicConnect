namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for JournalQueryDTO: the shared paging rules.
    /// </summary>
    public class JournalQueryDTOValidator: AbstractValidator<JournalQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the journal query.
        /// </summary>
        public JournalQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for JournalEntryDTO: the entry is not empty and fits its column.
    /// </summary>
    public class JournalEntryDTOValidator: AbstractValidator<JournalEntryDTO>
    {
        /// <summary>
        /// Declares the rules of the journal form.
        /// </summary>
        public JournalEntryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Entry).NotEmpty().WithMessage(ParishMessages.JournalEntryRequired).MaximumLength(PrayerTodayLimits.JournalEntryMaxLength).WithMessage(ParishMessages.JournalEntryTooLong);
        }
    }
}
