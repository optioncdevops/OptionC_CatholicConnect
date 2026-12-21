namespace CatholicConnect.DPCommon.Application.Validators.News
{
    /// <summary>
    /// FluentValidation validator for NewsDTO (add) and the base of the update: the category, the type, the title, the date and time, the author, the two descriptions
    /// (the rich text measured after sanitizing), the two links, the status, the publish and expiry instants, the tags, the roles and the parishes. Whether the category,
    /// the type, the roles and the parishes are offered to the caller's portal and diocese are business rules of the procedure (-5, -2, -6, -7). The parishes are required
    /// without All Parishes for a Diocese portal user only (UserContextData: no parish); the Parish portal ignores them.
    /// </summary>
    public class NewsDTOValidator: AbstractValidator<NewsDTO>
    {
        /// <summary>
        /// Declares the rules of the news form.
        /// </summary>
        /// <param name="userContext">The signed-in user: a Diocese portal user (no parish) must target parishes.</param>
        public NewsDTOValidator(UserContextData userContext)
        {
            ArgumentNullException.ThrowIfNull(userContext);
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsCategoryRequired);
            RuleFor(input => input.NewsType).InclusiveBetween(NewsLimits.NewsTypeVatican, NewsLimits.NewsTypeParish).WithMessage(DPCommonMessages.NewsTypeInvalid);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(DPCommonMessages.NewsTitleRequired).MaximumLength(NewsLimits.TitleMaxLength).WithMessage(DPCommonMessages.NewsTitleTooLong);
            RuleFor(input => input.NewsDate).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.NewsDateInvalid);
            RuleFor(input => input.NewsTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, NewsLimits.TimeFormat) is not null).WithMessage(DPCommonMessages.NewsTimeInvalid).When(input => !string.IsNullOrEmpty(input.NewsTime));
            RuleFor(input => input.Author).MaximumLength(NewsLimits.AuthorMaxLength).WithMessage(DPCommonMessages.NewsAuthorTooLong);
            RuleFor(input => input.ShortDescription).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DPCommonMessages.NewsShortDescriptionRequired).MaximumLength(NewsLimits.ShortDescriptionMaxLength).WithMessage(DPCommonMessages.NewsShortDescriptionTooLong);
            RuleFor(input => input.Description).Must(text => (ConversionHelper.ToSafeRichText(text) ?? string.Empty).Length <= NewsLimits.DescriptionMaxLength).WithMessage(DPCommonMessages.NewsDescriptionTooLong)
                .Must(text => ConversionHelper.RichTextLength(ConversionHelper.ToSafeRichText(text)) <= NewsLimits.DescriptionTextMaxLength).WithMessage(DPCommonMessages.NewsDescriptionTextTooLong);
            RuleFor(input => input.VideoUrl).MaximumLength(NewsLimits.UrlMaxLength).WithMessage(DPCommonMessages.NewsVideoUrlInvalid).Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.NewsVideoUrlInvalid).When(input => !string.IsNullOrWhiteSpace(input.VideoUrl));
            RuleFor(input => input.SourceUrl).MaximumLength(NewsLimits.UrlMaxLength).WithMessage(DPCommonMessages.NewsSourceUrlInvalid).Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.NewsSourceUrlInvalid).When(input => !string.IsNullOrWhiteSpace(input.SourceUrl));
            RuleFor(input => input.Status).InclusiveBetween(NewsLimits.StatusDraft, NewsLimits.StatusArchived).WithMessage(DPCommonMessages.NewsStatusInvalid);
            RuleFor(input => input.PublishAt).NotNull().WithMessage(DPCommonMessages.NewsPublishAtRequired);
            RuleFor(input => input.ExpiresAt).GreaterThan(input => input.PublishAt).WithMessage(DPCommonMessages.NewsExpiresAtBeforePublishAt).When(input => input.ExpiresAt is not null && input.PublishAt is not null);
            RuleFor(input => input.Tags).NotNull().WithMessage(DPCommonMessages.NewsTooManyTags).Must(tags => tags.Count <= NewsLimits.MaxTags).WithMessage(DPCommonMessages.NewsTooManyTags)
                .Must(tags => tags.All(tag => tag is not null && tag.Trim().Length is > 0 and <= NewsLimits.TagMaxLength)).WithMessage(DPCommonMessages.NewsTagInvalid)
                .Must(tags => tags.Select(tag => tag.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == tags.Count).WithMessage(DPCommonMessages.NewsTagDuplicate);
            RuleFor(input => input.RoleIds).NotNull().WithMessage(DPCommonMessages.NewsRolesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsRolesInvalid);
            RuleFor(input => input.ParishIds).NotNull().WithMessage(DPCommonMessages.NewsParishesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsParishesInvalid);
            RuleFor(input => input.ParishIds).Must(ids => ids is { Count: > 0 }).WithMessage(DPCommonMessages.NewsParishesRequired).When(input => !input.AllParishes && userContext.ParishId <= 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsUpdateDTO (update): the rules of the form and the identifier.
    /// </summary>
    public class NewsUpdateDTOValidator: AbstractValidator<NewsUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the form rules).</param>
        public NewsUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsDTOValidator(userContext));
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.NewsInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsBannerUploadDTO: the item and one image of at most 5 MB, with a file name that fits its column, a PNG or JPEG by its bytes.
    /// </summary>
    public class NewsBannerUploadDTOValidator: AbstractValidator<NewsBannerUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the banner upload.
        /// </summary>
        public NewsBannerUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NewsId).GreaterThan(0).WithMessage(DPCommonMessages.NewsInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => file!.Length <= NewsLimits.MaxImageBytes).WithMessage(DPCommonMessages.NewsImageTooLarge)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType != DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.NewsImageInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsFileUploadDTO: the item, the kind and the file: a gallery image (kind 1) is a PNG or JPEG of at most 5 MB, an attachment
    /// (kind 2) a PDF of at most 10 MB, both by their bytes; the file name fits its column. Whether the kind is full is a business rule of the procedure (-8).
    /// </summary>
    public class NewsFileUploadDTOValidator: AbstractValidator<NewsFileUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the file upload.
        /// </summary>
        public NewsFileUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NewsId).GreaterThan(0).WithMessage(DPCommonMessages.NewsInvalid);
            RuleFor(input => input.Kind).InclusiveBetween((int)NewsFileKind.Image, (int)NewsFileKind.Attachment).WithMessage(DPCommonMessages.NewsFileKindInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong);
            RuleFor(input => input.File).Must(file => file!.Length <= NewsLimits.MaxImageBytes).WithMessage(DPCommonMessages.NewsImageTooLarge)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType != DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.NewsImageInvalidType)
                .When(input => input.Kind == (int)NewsFileKind.Image && input.File is { Length: > 0 });
            RuleFor(input => input.File).Must(file => file!.Length <= NewsLimits.MaxAttachmentBytes).WithMessage(DPCommonMessages.NewsAttachmentTooLarge)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType == DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.NewsAttachmentInvalidType)
                .When(input => input.Kind == (int)NewsFileKind.Attachment && input.File is { Length: > 0 });
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsConvertEventDTO: the event and the news category are chosen. Whether the event may be converted (scope, Published, finished, not
    /// converted yet) and whether the category is offered are business rules of the procedure.
    /// </summary>
    public class NewsConvertEventDTOValidator: AbstractValidator<NewsConvertEventDTO>
    {
        /// <summary>
        /// Declares the rules of the conversion.
        /// </summary>
        public NewsConvertEventDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DPCommonMessages.ChurchEventInvalid);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsCategoryRequired);
        }
    }
}
