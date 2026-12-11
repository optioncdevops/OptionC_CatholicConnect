namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ParishReadingPlanQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class ParishReadingPlanQueryDTOValidator: AbstractValidator<ParishReadingPlanQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishReadingPlanQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortByStartDate or PrayerContentLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishReadingPlanItemDTO: the reference required and the texts within their columns.
    /// </summary>
    public class ParishReadingPlanItemDTOValidator: AbstractValidator<ParishReadingPlanItemDTO>
    {
        /// <summary>
        /// Declares the rules of one passage.
        /// </summary>
        public ParishReadingPlanItemDTOValidator()
        {
            RuleFor(input => input.Reference).NotEmpty().WithMessage(ParishMessages.PlanItemReferenceRequired).MaximumLength(PrayerContentLimits.ReferenceMaxLength).WithMessage(ParishMessages.ContentReferenceTooLong);
            RuleFor(input => input.Title).MaximumLength(PrayerContentLimits.ShortTitleMaxLength).WithMessage(ParishMessages.PlanItemTitleTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishReadingPlanBaseDTO: the title, the description, both dates (the end not before the start) and one to PrayerContentLimits.PlanItemsMaxCount valid passages.
    /// </summary>
    public class ParishReadingPlanBaseDTOValidator: AbstractValidator<ParishReadingPlanBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every reading plan save.
        /// </summary>
        public ParishReadingPlanBaseDTOValidator()
        {
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.ShortTitleMaxLength).WithMessage(ParishMessages.ContentShortTitleTooLong);
            RuleFor(input => input.Description).MaximumLength(PrayerContentLimits.DescriptionMaxLength).WithMessage(ParishMessages.ContentDescriptionTooLong);
            RuleFor(input => input.StartDate).NotNull().WithMessage(ParishMessages.ContentStartDateRequired);
            RuleFor(input => input.EndDate).NotNull().WithMessage(ParishMessages.ContentEndDateRequired);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(ParishMessages.ContentEndBeforeStart).When(input => input.StartDate is not null && input.EndDate is not null);
            RuleFor(input => input.Items).NotEmpty().WithMessage(ParishMessages.PlanItemsRequired);
            RuleFor(input => input.Items).Must(items => items.Count <= PrayerContentLimits.PlanItemsMaxCount).WithMessage(ParishMessages.PlanItemsTooMany);
            RuleForEach(input => input.Items).SetValidator(new ParishReadingPlanItemDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishReadingPlanDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class ParishReadingPlanDTOValidator: AbstractValidator<ParishReadingPlanDTO>
    {
        /// <summary>
        /// Declares the rules of the reading plan save.
        /// </summary>
        public ParishReadingPlanDTOValidator()
        {
            Include(new ParishReadingPlanBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.ParishReadingPlanNotFound);
        }
    }
}
