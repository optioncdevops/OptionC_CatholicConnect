namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for PrayerWallRequestDTO: "Pray for" is required, "Pray for", the optional intention and the optional "Posted as" name fit their columns, the category and the audience are known values.
    /// </summary>
    public class PrayerWallRequestDTOValidator: AbstractValidator<PrayerWallRequestDTO>
    {
        /// <summary>
        /// Declares the rules of the prayer request form.
        /// </summary>
        public PrayerWallRequestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PrayFor).NotEmpty().WithMessage(ParishMessages.PrayerPrayForRequired).MaximumLength(PrayerLimits.PrayForMaxLength).WithMessage(ParishMessages.PrayerPrayForTooLong);
            RuleFor(input => input.Intention).MaximumLength(PrayerLimits.IntentionMaxLength).WithMessage(ParishMessages.PrayerIntentionTooLong);
            RuleFor(input => input.PostedAs).MaximumLength(PrayerLimits.PostedAsMaxLength).WithMessage(ParishMessages.PrayerPostedAsTooLong);
            RuleFor(input => input.Category).IsInEnum().WithMessage(ParishMessages.PrayerCategoryInvalid);
            RuleFor(input => input.Audience).IsInEnum().WithMessage(ParishMessages.PrayerAudienceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerWallQueryDTO: the page and the page size are in range and the category, when given, is a known value.
    /// </summary>
    public class PrayerWallQueryDTOValidator: AbstractValidator<PrayerWallQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the wall query.
        /// </summary>
        public PrayerWallQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Category).IsInEnum().WithMessage(ParishMessages.PrayerCategoryInvalid).When(input => input.Category is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerMineQueryDTO: the shared paging rules.
    /// </summary>
    public class PrayerMineQueryDTOValidator: AbstractValidator<PrayerMineQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the own requests query.
        /// </summary>
        public PrayerMineQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
