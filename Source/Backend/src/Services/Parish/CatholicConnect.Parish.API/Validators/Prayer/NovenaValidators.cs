namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for NovenaQueryDTO: the shared paging rules.
    /// </summary>
    public class NovenaQueryDTOValidator: AbstractValidator<NovenaQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the novena query.
        /// </summary>
        public NovenaQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for NovenaJoinDTO: the novena is chosen, the reminder time (when given) is a time of day and the intention fits its column.
    /// </summary>
    public class NovenaJoinDTOValidator: AbstractValidator<NovenaJoinDTO>
    {
        /// <summary>
        /// Declares the rules of the join form.
        /// </summary>
        public NovenaJoinDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.NovenaInvalid);
            RuleFor(input => input.ReminderTime).Matches(NovenaLimits.ReminderTimePattern).WithMessage(ParishMessages.NovenaReminderInvalid).When(input => !string.IsNullOrEmpty(input.ReminderTime));
            RuleFor(input => input.Intention).MaximumLength(NovenaLimits.IntentionMaxLength).WithMessage(ParishMessages.NovenaIntentionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for NovenaDayDTO: the novena and the day are positive numbers.
    /// </summary>
    public class NovenaDayDTOValidator: AbstractValidator<NovenaDayDTO>
    {
        /// <summary>
        /// Declares the rules of the day body.
        /// </summary>
        public NovenaDayDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.NovenaInvalid);
            RuleFor(input => input.DayNo).GreaterThan(0).WithMessage(ParishMessages.NovenaDayInvalid);
        }
    }
}
