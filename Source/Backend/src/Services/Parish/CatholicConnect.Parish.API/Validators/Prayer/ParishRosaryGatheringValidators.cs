namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ParishRosaryGatheringQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class ParishRosaryGatheringQueryDTOValidator: AbstractValidator<ParishRosaryGatheringQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishRosaryGatheringQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortBySortOrder or PrayerContentLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishRosaryGatheringBaseDTO: the title required and the texts and the order within their columns.
    /// </summary>
    public class ParishRosaryGatheringBaseDTOValidator: AbstractValidator<ParishRosaryGatheringBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every gathering save.
        /// </summary>
        public ParishRosaryGatheringBaseDTOValidator()
        {
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.ShortTitleMaxLength).WithMessage(ParishMessages.ContentShortTitleTooLong);
            RuleFor(input => input.WhenText).MaximumLength(PrayerContentLimits.GatheringWhenMaxLength).WithMessage(ParishMessages.GatheringWhenTooLong);
            RuleFor(input => input.Tag).MaximumLength(PrayerContentLimits.GatheringTagMaxLength).WithMessage(ParishMessages.GatheringTagTooLong);
            RuleFor(input => input.SortOrder).InclusiveBetween(short.MinValue, short.MaxValue).WithMessage(ParishMessages.ContentSortOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishRosaryGatheringDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class ParishRosaryGatheringDTOValidator: AbstractValidator<ParishRosaryGatheringDTO>
    {
        /// <summary>
        /// Declares the rules of the gathering save.
        /// </summary>
        public ParishRosaryGatheringDTOValidator()
        {
            Include(new ParishRosaryGatheringBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.ParishRosaryGatheringNotFound);
        }
    }
}
