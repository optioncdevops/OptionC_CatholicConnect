namespace CatholicConnect.DPCommon.Application.Validators.Circular
{
    /// <summary>
    /// FluentValidation validator for CircularDTO (add) and the base of the update: the number, the title, the issue date, the issuer, the category, the language, the short
    /// description, the content (measured after sanitizing), the effective date, the read-out instruction, the acknowledgment, the circular to supersede, the status, the
    /// publish and expiry instants, the roles and the parishes. The texts are those of the frontend validator. Whether the issuer, the category, the language, the roles, the
    /// parishes and the circular to supersede are offered to the caller's portal and diocese, whether a Published circular has its file and whether the number is free are
    /// business rules of the procedure (-2 to -7, -9, -10). The parishes and the acknowledgment due date are checked for a Diocese portal user only (UserContextData: no
    /// parish); the Parish portal ignores them.
    /// </summary>
    public class CircularDTOValidator: AbstractValidator<CircularDTO>
    {
        /// <summary>
        /// Declares the rules of the circular form.
        /// </summary>
        /// <param name="userContext">The signed-in user: a Diocese portal user (no parish) must target parishes and date a required acknowledgment.</param>
        public CircularDTOValidator(UserContextData userContext)
        {
            ArgumentNullException.ThrowIfNull(userContext);
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CircularNumber).MaximumLength(CircularLimits.CircularNumberMaxLength).WithMessage(DPCommonMessages.CircularNumberTooLong)
                .Matches(CircularLimits.CircularNumberPattern).WithMessage(DPCommonMessages.CircularNumberInvalid);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(DPCommonMessages.NewsTitleRequired).MaximumLength(NewsLimits.TitleMaxLength).WithMessage(DPCommonMessages.NewsTitleTooLong);
            RuleFor(input => input.IssueDate).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.NewsletterIssueDateInvalid);
            RuleFor(input => input.IssuedById).GreaterThan(0).WithMessage(DPCommonMessages.CircularIssuedByRequired);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsCategoryRequired);
            RuleFor(input => input.LanguageId).GreaterThan(0).WithMessage(DPCommonMessages.CircularLanguageInvalid).When(input => input.LanguageId is not null);
            RuleFor(input => input.ShortDescription).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DPCommonMessages.NewsShortDescriptionRequired).MaximumLength(NewsLimits.ShortDescriptionMaxLength).WithMessage(DPCommonMessages.NewsShortDescriptionTooLong);
            RuleFor(input => input.Content).Must(text => (ConversionHelper.ToSafeRichText(text) ?? string.Empty).Length <= NewsLimits.DescriptionMaxLength).WithMessage(DPCommonMessages.CircularContentTooLong)
                .Must(text => ConversionHelper.RichTextLength(ConversionHelper.ToSafeRichText(text)) <= NewsLimits.DescriptionTextMaxLength).WithMessage(DPCommonMessages.CircularContentTextTooLong);
            RuleFor(input => input.EffectiveDate).Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.CircularEffectiveDateInvalid)
                .Must((input, date) => ConversionHelper.ToDateOnlyNull(input.IssueDate, NewsLimits.DateFormat) is not { } issued || ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) >= issued).WithMessage(DPCommonMessages.CircularEffectiveDateBeforeIssueDate)
                .When(input => !string.IsNullOrEmpty(input.EffectiveDate));
            RuleFor(input => input.ReadOutInstruction).MaximumLength(CircularLimits.ReadOutInstructionMaxLength).WithMessage(DPCommonMessages.CircularReadOutInstructionTooLong);
            RuleFor(input => input.AcknowledgmentDueDate).Must(date => !string.IsNullOrEmpty(date)).WithMessage(DPCommonMessages.CircularDueDateRequired)
                .Must(date => ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) is { Year: >= NewsLimits.DateYearMin and <= NewsLimits.DateYearMax }).WithMessage(DPCommonMessages.CircularDueDateInvalid)
                .Must((input, date) => ConversionHelper.ToDateOnlyNull(input.IssueDate, NewsLimits.DateFormat) is not { } issued || ConversionHelper.ToDateOnlyNull(date, NewsLimits.DateFormat) >= issued).WithMessage(DPCommonMessages.CircularDueDateBeforeIssueDate)
                .When(input => input.IsAcknowledgmentRequired && userContext.ParishId <= 0);
            RuleFor(input => input.SupersedesId).GreaterThan(0).WithMessage(DPCommonMessages.CircularSupersedesInvalid).When(input => input.SupersedesId is not null);
            RuleFor(input => input.Status).InclusiveBetween(CircularLimits.StatusDraft, CircularLimits.StatusWithdrawn).WithMessage(DPCommonMessages.NewsStatusInvalid);
            RuleFor(input => input.PublishAt).NotNull().WithMessage(DPCommonMessages.NewsPublishAtRequired);
            RuleFor(input => input.ExpiresAt).GreaterThan(input => input.PublishAt).WithMessage(DPCommonMessages.NewsExpiresAtBeforePublishAt).When(input => input.ExpiresAt is not null && input.PublishAt is not null);
            RuleFor(input => input.RoleIds).NotNull().WithMessage(DPCommonMessages.NewsRolesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsRolesInvalid);
            RuleFor(input => input.ParishIds).NotNull().WithMessage(DPCommonMessages.NewsParishesInvalid).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DPCommonMessages.NewsParishesInvalid);
            RuleFor(input => input.ParishIds).Must(ids => ids is { Count: > 0 }).WithMessage(DPCommonMessages.NewsParishesRequired).When(input => !input.AllParishes && userContext.ParishId <= 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for CircularUpdateDTO (update): the rules of the form and the identifier.
    /// </summary>
    public class CircularUpdateDTOValidator: AbstractValidator<CircularUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the form rules).</param>
        public CircularUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CircularDTOValidator(userContext));
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CircularIdDTO (AcknowledgeCircular): the circular identifier.
    /// </summary>
    public class CircularIdDTOValidator: AbstractValidator<CircularIdDTO>
    {
        /// <summary>
        /// Declares the rule of the circular identifier.
        /// </summary>
        public CircularIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CircularStatusDTO (SetCircularStatus): the circular identifier and the new status, 2 (republish) or 3 (withdraw). Whether the change is
    /// allowed from the current status is a business rule of the procedure (-13).
    /// </summary>
    public class CircularStatusDTOValidator: AbstractValidator<CircularStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status change.
        /// </summary>
        public CircularStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid);
            RuleFor(input => input.Status).InclusiveBetween(CircularLimits.StatusPublished, CircularLimits.StatusWithdrawn).WithMessage(DPCommonMessages.NewsStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CircularFileUploadDTO: the circular and one PDF of at most 10 MB by its bytes, with a file name that fits its column.
    /// </summary>
    public class CircularFileUploadDTOValidator: AbstractValidator<CircularFileUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the circular file upload.
        /// </summary>
        public CircularFileUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CircularId).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => file!.Length <= CircularLimits.MaxCircularFileBytes).WithMessage(DPCommonMessages.CircularFileTooLarge)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is { } type && type.ContentType == DPCommonFilePaths.PdfContentType).WithMessage(DPCommonMessages.CircularFileInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for CircularAttachmentUploadDTO: the circular and one PDF, PNG or JPEG of at most 10 MB by its bytes, with a file name that fits its column.
    /// Whether the circular already holds 10 attachments is a business rule of the procedure (-8).
    /// </summary>
    public class CircularAttachmentUploadDTOValidator: AbstractValidator<CircularAttachmentUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the attachment upload.
        /// </summary>
        public CircularAttachmentUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CircularId).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(DPCommonMessages.NewsFileRequired)
                .Must(file => file!.Length <= CircularLimits.MaxAttachmentBytes).WithMessage(DPCommonMessages.CircularAttachmentTooLarge)
                .Must(file => Path.GetFileName(file!.FileName).Length <= NewsLimits.OriginalNameMaxLength).WithMessage(DPCommonMessages.NewsFileNameTooLong)
                .MustAsync(async (file, _) => await NewsService.ReadFileTypeAsync(file!) is not null).WithMessage(DPCommonMessages.CircularAttachmentInvalidType);
        }
    }
}
