namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for LivestreamEventQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class LivestreamEventQueryDTOValidator: AbstractValidator<LivestreamEventQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public LivestreamEventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByStartsAt or PrayerContentLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for LivestreamEventBaseDTO: the title required, the texts and addresses within their columns, both times required and the end not before the start.
    /// </summary>
    public class LivestreamEventBaseDTOValidator: AbstractValidator<LivestreamEventBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every livestream event save.
        /// </summary>
        public LivestreamEventBaseDTOValidator()
        {
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.TitleMaxLength).WithMessage(ParishMessages.ContentTitleTooLong);
            RuleFor(input => input.Presider).MaximumLength(PrayerContentLimits.PresiderMaxLength).WithMessage(ParishMessages.ContentPresiderTooLong);
            RuleFor(input => input.WhenText).MaximumLength(PrayerContentLimits.WhenTextMaxLength).WithMessage(ParishMessages.ContentWhenTextTooLong);
            RuleFor(input => input.Tag).MaximumLength(PrayerContentLimits.TagMaxLength).WithMessage(ParishMessages.ContentTagTooLong);
            RuleFor(input => input.StreamUrl).Cascade(CascadeMode.Stop).MaximumLength(PrayerContentLimits.UrlMaxLength).WithMessage(ParishMessages.ContentUrlTooLong).Must(PrayerContentUrlRule.IsEmptyOrWebAddress).WithMessage(ParishMessages.StreamLinkInvalid);
            RuleFor(input => input.ReplayUrl).Cascade(CascadeMode.Stop).MaximumLength(PrayerContentLimits.UrlMaxLength).WithMessage(ParishMessages.ContentUrlTooLong).Must(PrayerContentUrlRule.IsEmptyOrWebAddress).WithMessage(ParishMessages.ReplayLinkInvalid);
            RuleFor(input => input.StartsAt).NotNull().WithMessage(ParishMessages.LivestreamStartRequired);
            RuleFor(input => input.EndsAt).NotNull().WithMessage(ParishMessages.LivestreamEndRequired);
            RuleFor(input => input.EndsAt).GreaterThan(input => input.StartsAt).WithMessage(ParishMessages.LivestreamEndNotAfterStart).When(input => input.StartsAt is not null && input.EndsAt is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for LivestreamEventDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class LivestreamEventDTOValidator: AbstractValidator<LivestreamEventDTO>
    {
        /// <summary>
        /// Declares the rules of the livestream event save.
        /// </summary>
        public LivestreamEventDTOValidator()
        {
            Include(new LivestreamEventBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.LivestreamEventNotFound);
        }
    }
}
