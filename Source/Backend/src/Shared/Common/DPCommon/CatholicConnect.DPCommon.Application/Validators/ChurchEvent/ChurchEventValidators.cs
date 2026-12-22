namespace CatholicConnect.DPCommon.Application.Validators.ChurchEvent
{
    /// <summary>
    /// FluentValidation validator for ChurchEventDTO (add) and the base of the update: the category, the title, the days and times, the place and links, the recurrence, the
    /// two descriptions (the rich text measured after sanitizing), the registration, the contact, the status, the publish and expiry instants, the roles and the parishes.
    /// A value a choice switches off (the times of an all-day event, the repeat end of a one-off event, the registration link and deadline without registration) is not
    /// checked: the service clears it. Whether the category, the roles and the parishes are offered to the caller's portal and diocese are business rules of the procedure
    /// (-5, -6, -7). The parishes are required without All Parishes for a Diocese portal user only (UserContextData: no parish); the Parish portal ignores them.
    /// </summary>
    public class ChurchEventDTOValidator: AbstractValidator<ChurchEventDTO>
    {
        /// <summary>
        /// Declares the rules of the event form.
        /// </summary>
        /// <param name="userContext">The signed-in user: a Diocese portal user (no parish) must target parishes.</param>
        public ChurchEventDTOValidator(UserContextData userContext)
        {
            ArgumentNullException.ThrowIfNull(userContext);
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsCategoryRequired);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(DPCommonMessages.NewsTitleRequired).MaximumLength(NewsLimits.TitleMaxLength).WithMessage(DPCommonMessages.NewsTitleTooLong);
            RuleFor(input => input.StartDate).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.ChurchEventStartDateInvalid);
            RuleFor(input => input.EndDate).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.ChurchEventEndDateInvalid);
            RuleFor(input => input.EndDate).Must((input, date) => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat)!.Value >= ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat)!.Value).WithMessage(DPCommonMessages.ChurchEventEndDateBeforeStartDate)
                .Must((input, date) => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat)!.Value.DayNumber - ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat)!.Value.DayNumber <= ChurchEventLimits.MaxEventDays).WithMessage(DPCommonMessages.ChurchEventTooLong)
                .When(input => ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat) is not null && ConversionHelper.ToDateOnlyNull(input.EndDate, NewsLimits.DateFormat) is not null);
            RuleFor(input => input.TimeFrom).Must(time => ConversionHelper.ToTimeOnlyNull(time, NewsLimits.TimeFormat) is not null).WithMessage(DPCommonMessages.ChurchEventTimeFromInvalid).When(input => !input.IsAllDay && !string.IsNullOrEmpty(input.TimeFrom));
            RuleFor(input => input.TimeTo).Must(time => ConversionHelper.ToTimeOnlyNull(time, NewsLimits.TimeFormat) is not null).WithMessage(DPCommonMessages.ChurchEventTimeToInvalid).When(input => !input.IsAllDay && !string.IsNullOrEmpty(input.TimeTo));
            RuleFor(input => input.TimeTo).Must((input, time) => ConversionHelper.ToTimeOnlyNull(time, NewsLimits.TimeFormat)!.Value > ConversionHelper.ToTimeOnlyNull(input.TimeFrom, NewsLimits.TimeFormat)!.Value).WithMessage(DPCommonMessages.ChurchEventTimeToBeforeTimeFrom)
                .When(input => !input.IsAllDay && input.StartDate == input.EndDate && ConversionHelper.ToTimeOnlyNull(input.TimeFrom, NewsLimits.TimeFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.TimeTo, NewsLimits.TimeFormat) is not null);
            RuleFor(input => input.ScheduleNote).MaximumLength(ChurchEventLimits.ScheduleNoteMaxLength).WithMessage(DPCommonMessages.ChurchEventScheduleNoteTooLong);
            RuleFor(input => input.VenueName).MaximumLength(ChurchEventLimits.VenueNameMaxLength).WithMessage(DPCommonMessages.ChurchEventVenueNameTooLong);
            RuleFor(input => input.Address).MaximumLength(ChurchEventLimits.AddressMaxLength).WithMessage(DPCommonMessages.ChurchEventAddressTooLong);
            RuleFor(input => input.MapUrl).MaximumLength(NewsLimits.UrlMaxLength).WithMessage(DPCommonMessages.ChurchEventMapUrlInvalid).Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.ChurchEventMapUrlInvalid).When(input => !string.IsNullOrWhiteSpace(input.MapUrl));
            RuleFor(input => input.OnlineMeetingUrl).MaximumLength(NewsLimits.UrlMaxLength).WithMessage(DPCommonMessages.ChurchEventOnlineMeetingUrlInvalid).Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.ChurchEventOnlineMeetingUrlInvalid).When(input => !string.IsNullOrWhiteSpace(input.OnlineMeetingUrl));
            RuleFor(input => input.Recurrence).InclusiveBetween(ChurchEventLimits.RecurrenceNone, ChurchEventLimits.RecurrenceMonthlyWeekday).WithMessage(DPCommonMessages.ChurchEventRecurrenceInvalid);
            RuleFor(input => input.RecurrenceUntil).Must(date => !string.IsNullOrWhiteSpace(date)).WithMessage(DPCommonMessages.ChurchEventRecurrenceUntilRequired)
                .Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.ChurchEventRecurrenceUntilInvalid)
                .When(input => input.Recurrence > ChurchEventLimits.RecurrenceNone);
            RuleFor(input => input.RecurrenceUntil).Must((input, date) => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat)!.Value > ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat)!.Value
                                                                         && ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat)!.Value <= ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat)!.Value.AddYears(ChurchEventLimits.MaxRecurrenceYears)).WithMessage(DPCommonMessages.ChurchEventRecurrenceUntilOutOfRange)
                .When(input => input.Recurrence > ChurchEventLimits.RecurrenceNone && ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat) is not null && ConversionHelper.ToDateOnlyNull(input.RecurrenceUntil, NewsLimits.DateFormat) is not null);
            RuleFor(input => input.ShortDescription).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DPCommonMessages.NewsShortDescriptionRequired).MaximumLength(NewsLimits.ShortDescriptionMaxLength).WithMessage(DPCommonMessages.NewsShortDescriptionTooLong);
            RuleFor(input => input.Description).Must(text => (ConversionHelper.ToSafeRichText(text) ?? string.Empty).Length <= NewsLimits.DescriptionMaxLength).WithMessage(DPCommonMessages.NewsDescriptionTooLong)
                .Must(text => ConversionHelper.RichTextLength(ConversionHelper.ToSafeRichText(text)) <= NewsLimits.DescriptionTextMaxLength).WithMessage(DPCommonMessages.NewsDescriptionTextTooLong);
            RuleFor(input => input.RegistrationUrl).MaximumLength(NewsLimits.UrlMaxLength).WithMessage(DPCommonMessages.ChurchEventRegistrationUrlInvalid).Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.ChurchEventRegistrationUrlInvalid).When(input => input.IsRegistrationRequired && !string.IsNullOrWhiteSpace(input.RegistrationUrl));
            RuleFor(input => input.RegistrationDeadline).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.ChurchEventRegistrationDeadlineInvalid).When(input => input.IsRegistrationRequired && !string.IsNullOrWhiteSpace(input.RegistrationDeadline));
            RuleFor(input => input.RegistrationDeadline).Must((input, date) => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat)!.Value <= ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat)!.Value).WithMessage(DPCommonMessages.ChurchEventRegistrationDeadlineAfterStartDate)
                .When(input => input.IsRegistrationRequired && ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat) is not null && ConversionHelper.ToDateOnlyNull(input.RegistrationDeadline, NewsLimits.DateFormat) is not null);
            RuleFor(input => input.CostInfo).MaximumLength(ChurchEventLimits.CostInfoMaxLength).WithMessage(DPCommonMessages.ChurchEventCostInfoTooLong);
            RuleFor(input => input.ContactName).MaximumLength(ChurchEventLimits.ContactNameMaxLength).WithMessage(DPCommonMessages.ChurchEventContactNameTooLong);
            RuleFor(input => input.ContactEmail).MaximumLength(ChurchEventLimits.ContactEmailMaxLength).WithMessage(DPCommonMessages.ChurchEventContactEmailInvalid).EmailAddress().WithMessage(DPCommonMessages.ChurchEventContactEmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.ContactEmail));
            RuleFor(input => input.ContactPhone).MaximumLength(ChurchEventLimits.ContactPhoneMaxLength).WithMessage(DPCommonMessages.ChurchEventContactPhoneTooLong);
            RuleFor(input => input.Status).InclusiveBetween(NewsLimits.StatusDraft, NewsLimits.StatusArchived).WithMessage(DPCommonMessages.NewsStatusInvalid);
            RuleFor(input => input.PublishAt).NotNull().WithMessage(DPCommonMessages.NewsPublishAtRequired);
            RuleFor(input => input.ExpiresAt).GreaterThan(input => input.PublishAt).WithMessage(DPCommonMessages.NewsExpiresAtBeforePublishAt).When(input => input.ExpiresAt is not null && input.PublishAt is not null);
            RuleFor(input => input.RoleIds).NotNull().WithMessage(DPCommonMessages.NewsRolesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsRolesInvalid);
            RuleFor(input => input.ParishIds).NotNull().WithMessage(DPCommonMessages.NewsParishesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsParishesInvalid);
            RuleFor(input => input.ParishIds).Must(ids => ids is { Count: > 0 }).WithMessage(DPCommonMessages.NewsParishesRequired).When(input => !input.AllParishes && userContext.ParishId <= 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChurchEventUpdateDTO (update): the rules of the form and the identifier.
    /// </summary>
    public class ChurchEventUpdateDTOValidator: AbstractValidator<ChurchEventUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the form rules).</param>
        public ChurchEventUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ChurchEventDTOValidator(userContext));
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.ChurchEventInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChurchEventBannerUploadDTO: the event and one image of at most 5 MB, with a file name that fits its column, a PNG or JPEG by its bytes.
    /// </summary>
    public class ChurchEventBannerUploadDTOValidator: AbstractValidator<ChurchEventBannerUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the banner upload.
        /// </summary>
        public ChurchEventBannerUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DPCommonMessages.ChurchEventInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => file!.Length <= NewsLimits.MaxImageBytes).WithMessage(DPCommonMessages.NewsImageTooLarge)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType != DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.NewsImageInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChurchEventFileUploadDTO: the event, the kind and the file: a gallery image (kind 1) is a PNG or JPEG of at most 5 MB, a flyer (kind 2)
    /// a PNG, JPEG or PDF of at most 10 MB, both by their bytes; the file name fits its column. Whether the gallery is full is a business rule of the procedure (-8).
    /// </summary>
    public class ChurchEventFileUploadDTOValidator: AbstractValidator<ChurchEventFileUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the file upload.
        /// </summary>
        public ChurchEventFileUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DPCommonMessages.ChurchEventInvalid);
            RuleFor(input => input.Kind).InclusiveBetween((int)ChurchEventFileKind.Image, (int)ChurchEventFileKind.Flyer).WithMessage(DPCommonMessages.NewsFileKindInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong);
            RuleFor(input => input.File).Must(file => file!.Length <= NewsLimits.MaxImageBytes).WithMessage(DPCommonMessages.NewsImageTooLarge)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType != DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.NewsImageInvalidType)
                .When(input => input.Kind == (int)ChurchEventFileKind.Image && input.File is { Length: > 0 });
            RuleFor(input => input.File).Must(file => file!.Length <= ChurchEventLimits.MaxFlyerBytes).WithMessage(DPCommonMessages.ChurchEventFlyerTooLarge)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is not null).WithMessage(DPCommonMessages.ChurchEventFlyerInvalidType)
                .When(input => input.Kind == (int)ChurchEventFileKind.Flyer && input.File is { Length: > 0 });
        }
    }
}
