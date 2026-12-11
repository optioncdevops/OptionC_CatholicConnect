namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for AdorationHourQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class AdorationHourQueryDTOValidator: AbstractValidator<AdorationHourQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public AdorationHourQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByDate or PrayerContentLimits.SortByHour).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for AdorationHourBaseDTO: the day required, a start hour of 0 to 23 and a location within its column.
    /// </summary>
    public class AdorationHourBaseDTOValidator: AbstractValidator<AdorationHourBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every adoration hour save.
        /// </summary>
        public AdorationHourBaseDTOValidator()
        {
            RuleFor(input => input.Date).NotNull().WithMessage(ParishMessages.AdorationDayRequired);
            RuleFor(input => input.StartHour).InclusiveBetween(0, PrayerContentLimits.LastHour).WithMessage(ParishMessages.AdorationHourInvalid);
            RuleFor(input => input.Location).MaximumLength(PrayerContentLimits.LocationMaxLength).WithMessage(ParishMessages.AdorationLocationTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AdorationHourDTO: the shared rules, an identifier that is not negative and, when given, an end hour from the start hour to 23.
    /// </summary>
    public class AdorationHourDTOValidator: AbstractValidator<AdorationHourDTO>
    {
        /// <summary>
        /// Declares the rules of the adoration hour save.
        /// </summary>
        public AdorationHourDTOValidator()
        {
            Include(new AdorationHourBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.AdorationHourNotFound);
            RuleFor(input => input.EndHour).InclusiveBetween(0, PrayerContentLimits.LastHour).WithMessage(ParishMessages.AdorationEndHourInvalid).When(input => input.EndHour is not null);
            RuleFor(input => input.EndHour).GreaterThanOrEqualTo(input => input.StartHour).WithMessage(ParishMessages.AdorationEndHourInvalid).When(input => input.EndHour is not null);
        }
    }
}
