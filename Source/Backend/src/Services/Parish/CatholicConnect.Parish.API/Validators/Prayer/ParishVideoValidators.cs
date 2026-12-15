namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ParishVideoQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class ParishVideoQueryDTOValidator: AbstractValidator<ParishVideoQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishVideoQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByPublishedOn or PrayerContentLimits.SortByTitle or PrayerContentLimits.SortByKind).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishVideoBaseDTO: a kind of 1 or 2, the title required, the texts and the address within their columns, a duration that is not negative and a published date.
    /// </summary>
    public class ParishVideoBaseDTOValidator: AbstractValidator<ParishVideoBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every video save.
        /// </summary>
        public ParishVideoBaseDTOValidator()
        {
            RuleFor(input => input.Kind).InclusiveBetween(1, 2).WithMessage(ParishMessages.VideoKindInvalid);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.TitleMaxLength).WithMessage(ParishMessages.ContentTitleTooLong);
            RuleFor(input => input.Subtitle).MaximumLength(PrayerContentLimits.SubtitleMaxLength).WithMessage(ParishMessages.ContentSubtitleTooLong);
            RuleFor(input => input.Category).NotEmpty().WithMessage(ParishMessages.VideoCategoryRequired).MaximumLength(PrayerContentLimits.TagMaxLength).WithMessage(ParishMessages.ContentTagTooLong);
            RuleFor(input => input.DurationSeconds).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.VideoDurationInvalid);
            RuleFor(input => input.VideoUrl).Cascade(CascadeMode.Stop).MaximumLength(PrayerContentLimits.UrlMaxLength).WithMessage(ParishMessages.ContentUrlTooLong).Must(PrayerContentUrlRule.IsEmptyOrWebAddress).WithMessage(ParishMessages.VideoLinkInvalid);
            RuleFor(input => input.PublishedOn).NotNull().WithMessage(ParishMessages.VideoPublishedRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishVideoDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class ParishVideoDTOValidator: AbstractValidator<ParishVideoDTO>
    {
        /// <summary>
        /// Declares the rules of the video save.
        /// </summary>
        public ParishVideoDTOValidator()
        {
            Include(new ParishVideoBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.ParishVideoNotFound);
        }
    }
}
