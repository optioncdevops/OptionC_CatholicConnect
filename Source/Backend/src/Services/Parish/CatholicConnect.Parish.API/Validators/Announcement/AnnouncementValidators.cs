namespace CatholicConnect.Parish.API.Validators.Announcement
{
    /// <summary>
    /// FluentValidation validator for AnnouncementBaseDTO: the title and the content required and within their bounds, Date From required, Date To not before
    /// it, one to twenty distinct non-zero audiences. Whether the title is free in the parish and the audiences are ones a parish may address are rules of the
    /// procedure.
    /// </summary>
    public class AnnouncementBaseDTOValidator: AbstractValidator<AnnouncementBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the announcement forms.
        /// </summary>
        public AnnouncementBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.AnnouncementTitleRequired).MaximumLength(AnnouncementLimits.TitleMaxLength).WithMessage(ParishMessages.AnnouncementTitleTooLong);
            RuleFor(input => input.Content).NotEmpty().WithMessage(ParishMessages.AnnouncementContentRequired).Must(content => ConversionHelper.ToSafeRichText(content) is not null).WithMessage(ParishMessages.AnnouncementContentRequired).MaximumLength(AnnouncementLimits.ContentMaxLength).WithMessage(ParishMessages.AnnouncementContentTooLong);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(ParishMessages.AnnouncementDateFromRequired);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.AnnouncementDateToBeforeDateFrom).When(input => input.DateFrom is not null && input.DateTo is not null);
            RuleFor(input => input.AudienceIds).NotEmpty().WithMessage(ParishMessages.AnnouncementAudienceRequired)
                .Must(audienceIds => audienceIds.Count <= AnnouncementLimits.AudiencesMax).WithMessage(ParishMessages.AnnouncementAudienceInvalid)
                .Must(audienceIds => audienceIds.Distinct().Count() == audienceIds.Count).WithMessage(ParishMessages.AnnouncementAudienceInvalid);
            RuleForEach(input => input.AudienceIds).NotEqual(0).WithMessage(ParishMessages.AnnouncementAudienceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnnouncementDTO (add): the shared rules.
    /// </summary>
    public class AnnouncementDTOValidator: AbstractValidator<AnnouncementDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public AnnouncementDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AnnouncementBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for AnnouncementUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class AnnouncementUpdateDTOValidator: AbstractValidator<AnnouncementUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public AnnouncementUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AnnouncementBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.AnnouncementInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnnouncementQueryDTO: the shared paging, search and sort rules, the sort whitelist (dateFrom, title), and the optional
    /// range: both days or neither, the last not before the first, at most AnnouncementLimits.RangeMaxDays days counted inclusively.
    /// </summary>
    public class AnnouncementQueryDTOValidator: AbstractValidator<AnnouncementQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public AnnouncementQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is AnnouncementLimits.SortByDateFrom or AnnouncementLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.FromDate).NotNull().WithMessage(ParishMessages.AnnouncementRangeIncomplete).When(input => input.ToDate is not null);
            RuleFor(input => input.ToDate).NotNull().WithMessage(ParishMessages.AnnouncementRangeIncomplete).When(input => input.FromDate is not null);
            RuleFor(input => input.ToDate).GreaterThanOrEqualTo(input => input.FromDate).WithMessage(ParishMessages.AnnouncementDateToBeforeDateFrom)
                .Must((input, to) => to is DateTime last && input.FromDate is DateTime first && (last - first).TotalDays < AnnouncementLimits.RangeMaxDays).WithMessage(ParishMessages.AnnouncementRangeTooLong)
                .When(input => input.FromDate is not null && input.ToDate is not null);
        }
    }
}
