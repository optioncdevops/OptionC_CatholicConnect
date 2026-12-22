namespace CatholicConnect.DPCommon.Application.Validators.Newsletter
{
    /// <summary>
    /// FluentValidation validator for NewsletterDTO (add) and the base of the update: the publication, the title, the issue period and date, the short description, the source
    /// type and its external link, the status, the publish and expiry instants, the roles and the parishes. The texts are those of the frontend validator. The external link of a
    /// File newsletter is not checked: the service clears it. Whether the publication, the roles and the parishes are offered to the caller's portal and diocese, and whether a
    /// Published File newsletter has its file, are business rules of the procedure (-5, -6, -7, -9). The parishes are required without All Parishes for a Diocese portal user only
    /// (UserContextData: no parish); the Parish portal ignores them.
    /// </summary>
    public class NewsletterDTOValidator: AbstractValidator<NewsletterDTO>
    {
        /// <summary>
        /// Declares the rules of the newsletter form.
        /// </summary>
        /// <param name="userContext">The signed-in user: a Diocese portal user (no parish) must target parishes.</param>
        public NewsletterDTOValidator(UserContextData userContext)
        {
            ArgumentNullException.ThrowIfNull(userContext);
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PublicationId).GreaterThan(0).WithMessage(DPCommonMessages.NewsletterPublicationRequired);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(DPCommonMessages.NewsTitleRequired).MaximumLength(NewsLimits.TitleMaxLength).WithMessage(DPCommonMessages.NewsTitleTooLong);
            RuleFor(input => input.IssuePeriod).MaximumLength(NewsletterLimits.IssuePeriodMaxLength).WithMessage(DPCommonMessages.NewsletterIssuePeriodTooLong);
            RuleFor(input => input.IssueDate).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.NewsletterIssueDateInvalid);
            RuleFor(input => input.ShortDescription).MaximumLength(NewsLimits.ShortDescriptionMaxLength).WithMessage(DPCommonMessages.NewsShortDescriptionTooLong);
            RuleFor(input => input.SourceType).InclusiveBetween(NewsletterLimits.SourceTypeFile, NewsletterLimits.SourceTypeExternalLink).WithMessage(DPCommonMessages.NewsletterSourceTypeInvalid);
            RuleFor(input => input.ExternalUrl).Must(url => !string.IsNullOrWhiteSpace(url)).WithMessage(DPCommonMessages.NewsletterExternalUrlRequired)
                .MaximumLength(NewsLimits.UrlMaxLength).WithMessage(DPCommonMessages.NewsletterExternalUrlInvalid)
                .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.NewsletterExternalUrlInvalid)
                .When(input => input.SourceType == NewsletterLimits.SourceTypeExternalLink);
            RuleFor(input => input.Status).InclusiveBetween(NewsLimits.StatusDraft, NewsLimits.StatusArchived).WithMessage(DPCommonMessages.NewsStatusInvalid);
            RuleFor(input => input.PublishAt).NotNull().WithMessage(DPCommonMessages.NewsPublishAtRequired);
            RuleFor(input => input.ExpiresAt).GreaterThan(input => input.PublishAt).WithMessage(DPCommonMessages.NewsExpiresAtBeforePublishAt).When(input => input.ExpiresAt is not null && input.PublishAt is not null);
            RuleFor(input => input.RoleIds).NotNull().WithMessage(DPCommonMessages.NewsRolesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsRolesInvalid);
            RuleFor(input => input.ParishIds).NotNull().WithMessage(DPCommonMessages.NewsParishesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsParishesInvalid);
            RuleFor(input => input.ParishIds).Must(ids => ids is { Count: > 0 }).WithMessage(DPCommonMessages.NewsParishesRequired).When(input => !input.AllParishes && userContext.ParishId <= 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterUpdateDTO (update): the rules of the form and the identifier.
    /// </summary>
    public class NewsletterUpdateDTOValidator: AbstractValidator<NewsletterUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the form rules).</param>
        public NewsletterUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsletterDTOValidator(userContext));
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.NewsletterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterCurrentDTO (SetCurrentNewsletter): the newsletter identifier.
    /// </summary>
    public class NewsletterCurrentDTOValidator: AbstractValidator<NewsletterCurrentDTO>
    {
        /// <summary>
        /// Declares the rules of the current-issue switch.
        /// </summary>
        public NewsletterCurrentDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.NewsletterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterCoverUploadDTO: the newsletter and one image of at most 5 MB, with a file name that fits its column, a PNG or JPEG by its bytes.
    /// </summary>
    public class NewsletterCoverUploadDTOValidator: AbstractValidator<NewsletterCoverUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the cover upload.
        /// </summary>
        public NewsletterCoverUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NewsletterId).GreaterThan(0).WithMessage(DPCommonMessages.NewsletterInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => file!.Length <= NewsLimits.MaxImageBytes).WithMessage(DPCommonMessages.NewsletterCoverTooLarge)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType != DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.NewsletterCoverInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterIssueFileUploadDTO: the newsletter and one file of at most 10 MB, with a file name that fits its column, a PDF, PNG or JPEG by its
    /// bytes.
    /// </summary>
    public class NewsletterIssueFileUploadDTOValidator: AbstractValidator<NewsletterIssueFileUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the issue file upload.
        /// </summary>
        public NewsletterIssueFileUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NewsletterId).GreaterThan(0).WithMessage(DPCommonMessages.NewsletterInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => file!.Length <= NewsletterLimits.MaxIssueFileBytes).WithMessage(DPCommonMessages.NewsletterFileTooLarge)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is not null).WithMessage(DPCommonMessages.NewsletterFileInvalidType);
        }
    }
}
