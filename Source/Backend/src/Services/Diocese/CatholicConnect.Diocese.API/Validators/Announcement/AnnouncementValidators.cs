namespace CatholicConnect.Diocese.API.Validators.Announcement
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of an announcement (the legacy announcement form): the title required with the length of the dbo.Announcement column, the text
    /// required within 20,000 characters of HTML (counted again after the service removes any markup outside the rich-text allow-list, so the saved text still fits), the first day given, the last day not before the first, and the audience: at least one code, no more than the limit, each a role (positive) or a
    /// special audience (-1 to -6) and none twice. Whether a code is one the diocese offers and a duplicate title are business rules of the procedure.
    /// </summary>
    public class AnnouncementBaseDTOValidator: AbstractValidator<AnnouncementBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the announcement form.
        /// </summary>
        public AnnouncementBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(DioceseMessages.AnnouncementTitleRequired).MaximumLength(AnnouncementLimits.TitleMaxLength).WithMessage(DioceseMessages.AnnouncementTitleTooLong)
                .Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.AnnouncementTitleHasMarkup);
            RuleFor(input => input.Content).NotEmpty().WithMessage(DioceseMessages.AnnouncementContentRequired).Must(content => ConversionHelper.ToSafeRichText(content) is not null).WithMessage(DioceseMessages.AnnouncementContentRequired)
                .MaximumLength(AnnouncementLimits.ContentMaxLength).WithMessage(DioceseMessages.AnnouncementContentTooLong)
                .Must(content => (ConversionHelper.ToSafeRichText(content) ?? string.Empty).Length <= AnnouncementLimits.ContentMaxLength).WithMessage(DioceseMessages.AnnouncementContentTooLong)
                .Must(content => ConversionHelper.RichTextLength(ConversionHelper.ToSafeRichText(content)) <= AnnouncementLimits.ContentTextMaxLength).WithMessage(DioceseMessages.AnnouncementContentTextTooLong);
            RuleFor(input => input.DateFrom).Must(date => date != default).WithMessage(DioceseMessages.AnnouncementDateFromRequired);
            RuleFor(input => input.DateTo).Must((input, dateTo) => dateTo is null || dateTo.Value.Date >= input.DateFrom.Date).WithMessage(DioceseMessages.AnnouncementDateToBeforeFrom);
            RuleFor(input => input.AudienceIds).NotNull().WithMessage(DioceseMessages.AnnouncementAudienceRequired).Must(ids => ids.Count > 0).WithMessage(DioceseMessages.AnnouncementAudienceRequired)
                .Must(ids => ids.Count <= AnnouncementLimits.MaxAudiences).WithMessage(DioceseMessages.AnnouncementAudienceTooMany)
                .Must(ids => ids.All(id => id is > 0 or (>= AnnouncementLimits.SpecialAudienceMin and <= AnnouncementLimits.SpecialAudienceMax)) && ids.Distinct().Count() == ids.Count)
                .WithMessage(DioceseMessages.AnnouncementAudienceCodeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnnouncementDTO (add): the shared rules, and a new announcement may not be over already: its last day (Date To, or Date From
    /// when it has no end) is today or later on the server clock. An edit of an old announcement is not refused.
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
            RuleFor(input => input.DateTo).Must((input, dateTo) => (dateTo ?? input.DateFrom).Date >= DateTime.Today).When(input => input.DateFrom != default).WithMessage(DioceseMessages.AnnouncementAlreadyExpired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnnouncementUpdateDTO (update): the shared rules plus the identifier.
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
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.AnnouncementIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnnouncementQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator), and the previous-announcements range: both dates or neither,
    /// the end not before the start.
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
            RuleFor(input => input.ToDate).NotNull().When(input => input.FromDate is not null).WithMessage(DioceseMessages.AnnouncementRangeIncomplete);
            RuleFor(input => input.FromDate).NotNull().When(input => input.ToDate is not null).WithMessage(DioceseMessages.AnnouncementRangeIncomplete);
            RuleFor(input => input.ToDate).Must((input, toDate) => toDate is null || input.FromDate is null || toDate.Value.Date >= input.FromDate.Value.Date).WithMessage(DioceseMessages.AnnouncementRangeInverted);
        }
    }
}
