namespace CatholicConnect.Parish.API.Validators.DocumentLibrary
{
    /// <summary>
    /// FluentValidation validator for DocumentCategoryDTO: the name required and within its column, the description within its column and the display order
    /// between 0 and 999. Whether the name is free in the parish is a rule of the procedure (409).
    /// </summary>
    public class DocumentCategoryDTOValidator: AbstractValidator<DocumentCategoryDTO>
    {
        /// <summary>
        /// Declares the rules of the category add form.
        /// </summary>
        public DocumentCategoryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.DocumentCategoryNameRequired).MaximumLength(DocumentLimits.CategoryNameMaxLength).WithMessage(ParishMessages.DocumentCategoryNameTooLong);
            RuleFor(input => input.Description).MaximumLength(DocumentLimits.CategoryDescriptionMaxLength).WithMessage(ParishMessages.DocumentCategoryDescriptionTooLong);
            RuleFor(input => input.SortOrder).InclusiveBetween(0, DocumentLimits.CategorySortOrderMax).WithMessage(ParishMessages.DocumentCategorySortOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentCategoryUpdateDTO: the identifier and the rules of the add form.
    /// </summary>
    public class DocumentCategoryUpdateDTOValidator: AbstractValidator<DocumentCategoryUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the category edit form.
        /// </summary>
        public DocumentCategoryUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DocumentCategoryInvalid);
            Include(new DocumentCategoryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentCategoryQueryDTO: the shared paging, search and sort rules and the sort whitelist (sortOrder, name, documents, status).
    /// </summary>
    public class DocumentCategoryQueryDTOValidator: AbstractValidator<DocumentCategoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the category list query.
        /// </summary>
        public DocumentCategoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.CategorySortBySortOrder or DocumentLimits.CategorySortByName or DocumentLimits.CategorySortByDocuments or DocumentLimits.CategorySortByStatus)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentBaseDTO: the category, the title, the description, the access mode, the link (required for a Link document and a
    /// portal page starting with / or an https address, none otherwise), the keywords, the tag and its date, the publish and expiry days, and a given file: none
    /// for a Link document, otherwise at most 10 MB with a name that fits its column, an extension the access mode accepts and its language. Whether the file's
    /// bytes agree with its extension is checked by the service (422); whether the category and the language are active, the title is free and the featured
    /// limit is kept are rules of the procedure. Phase DC3: the access mode Online Form (no file and no language), the audience (All Parishioners, or Selected
    /// Families with 1 to 500 distinct positive families) and the personalised flag (View Only or View And Download only, with a PDF file when one is sent);
    /// whether the families belong to the parish and whether the PDF has form fields are checked by the procedure and the service (422).
    /// </summary>
    public class DocumentBaseDTOValidator: AbstractValidator<DocumentBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the document forms.
        /// </summary>
        public DocumentBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.DocumentCategoryInvalid);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.DocumentTitleRequired).MaximumLength(DocumentLimits.TitleMaxLength).WithMessage(ParishMessages.DocumentTitleTooLong);
            RuleFor(input => input.Description).MaximumLength(DocumentLimits.DescriptionMaxLength).WithMessage(ParishMessages.DocumentDescriptionTooLong);
            RuleFor(input => input.AccessMode).Must(mode => mode is DocumentLimits.AccessModeViewOnly or DocumentLimits.AccessModeViewAndDownload or DocumentLimits.AccessModeLink or DocumentLimits.AccessModeOnlineForm).WithMessage(ParishMessages.DocumentAccessModeInvalid);
            RuleFor(input => input.LinkUrl).NotEmpty().WithMessage(ParishMessages.DocumentLinkRequired).MaximumLength(DocumentLimits.LinkUrlMaxLength).WithMessage(ParishMessages.DocumentLinkTooLong)
                .Must(link => link is not null && ((link.StartsWith(DocumentLimits.PortalLinkPrefix, StringComparison.Ordinal) && !link.StartsWith(DocumentLimits.ProtocolRelativePrefix, StringComparison.Ordinal))
                    || (link.StartsWith(DocumentLimits.HttpsLinkPrefix, StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)))
                .WithMessage(ParishMessages.DocumentLinkInvalid)
                .When(input => input.AccessMode == DocumentLimits.AccessModeLink);
            RuleFor(input => input.LinkUrl).Empty().WithMessage(ParishMessages.DocumentLinkNotAllowed).When(input => input.AccessMode != DocumentLimits.AccessModeLink);
            RuleFor(input => input.Keywords).MaximumLength(DocumentLimits.KeywordsMaxLength).WithMessage(ParishMessages.DocumentKeywordsTooLong);
            RuleFor(input => input.TagText).MaximumLength(DocumentLimits.TagTextMaxLength).WithMessage(ParishMessages.DocumentTagTooLong);
            RuleFor(input => input.TagDate).Null().WithMessage(ParishMessages.DocumentTagDateWithoutTag).When(input => string.IsNullOrWhiteSpace(input.TagText));
            RuleFor(input => input.RemindDue).Must((input, _) => !string.IsNullOrWhiteSpace(input.TagText) && input.TagDate is not null).WithMessage(ParishMessages.DocumentRemindDueNeedsTagDate)
                .When(input => input.RemindDue);
            RuleFor(input => input.ExpireOn).GreaterThanOrEqualTo(input => input.PublishFrom).WithMessage(ParishMessages.DocumentExpireBeforePublish).When(input => input.PublishFrom is not null && input.ExpireOn is not null);
            RuleFor(input => input.File).Must(file => file is not { Length: > 0 }).WithMessage(ParishMessages.DocumentFileNotAllowedForLink).When(input => input.AccessMode == DocumentLimits.AccessModeLink);
            RuleFor(input => input.File).Must(file => file is not { Length: > 0 }).WithMessage(ParishMessages.DocumentFileNotAllowedForOnlineForm).When(input => input.AccessMode == DocumentLimits.AccessModeOnlineForm);
            RuleFor(input => input.File).Must(file => file is not null && file.Length <= DocumentLimits.MaxFileBytes).WithMessage(ParishMessages.DocumentFileTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= DocumentLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.DocumentFileNameTooLong)
                .Must(file => file is not null && DocumentLimits.ViewAndDownloadExtensions.Any(extension => string.Equals(extension, Path.GetExtension(file.FileName), StringComparison.OrdinalIgnoreCase))).WithMessage(ParishMessages.DocumentFileTypeNotAllowed)
                .Must((input, file) => input.AccessMode != DocumentLimits.AccessModeViewOnly || (file is not null && DocumentLimits.ViewOnlyExtensions.Any(extension => string.Equals(extension, Path.GetExtension(file.FileName), StringComparison.OrdinalIgnoreCase))))
                .WithMessage(ParishMessages.DocumentViewOnlyFileTypeNotAllowed)
                .When(input => input.AccessMode is not (DocumentLimits.AccessModeLink or DocumentLimits.AccessModeOnlineForm) && input.File is { Length: > 0 });
            RuleFor(input => input.LanguageId).NotNull().WithMessage(ParishMessages.DocumentLanguageRequired).GreaterThan(0).WithMessage(ParishMessages.DocumentLanguageInvalid)
                .When(input => input.AccessMode is not (DocumentLimits.AccessModeLink or DocumentLimits.AccessModeOnlineForm) && input.File is { Length: > 0 });
            RuleFor(input => input.Audience).Must(audience => audience is DocumentLimits.AudienceAllParishioners or DocumentLimits.AudienceSelectedFamilies).WithMessage(ParishMessages.DocumentAudienceInvalid);
            RuleFor(input => input.FamilyIds).NotEmpty().WithMessage(ParishMessages.DocumentAudienceFamiliesRequired)
                .Must(ids => ids.Count <= DocumentLimits.MaxAudienceFamilies).WithMessage(ParishMessages.DocumentAudienceFamiliesTooMany)
                .Must(ids => ids.TrueForAll(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(ParishMessages.DocumentAudienceFamilyInvalid)
                .When(input => input.Audience == DocumentLimits.AudienceSelectedFamilies);
            RuleFor(input => input.IsPersonalised).Must((input, _) => input.AccessMode is DocumentLimits.AccessModeViewOnly or DocumentLimits.AccessModeViewAndDownload).WithMessage(ParishMessages.DocumentPersonalisedModeInvalid)
                .Must((input, _) => input.File is not { Length: > 0 } || string.Equals(Path.GetExtension(input.File.FileName), DocumentLimits.PdfExtension, StringComparison.OrdinalIgnoreCase)).WithMessage(ParishMessages.DocumentPersonalisedNeedsPdf)
                .When(input => input.IsPersonalised);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentDTO (add): the shared rules, the status (1 Draft or 2 Published) and the file required unless it is a Link document.
    /// </summary>
    public class DocumentDTOValidator: AbstractValidator<DocumentDTO>
    {
        /// <summary>
        /// Declares the rules of the document add form.
        /// </summary>
        public DocumentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DocumentBaseDTOValidator());
            RuleFor(input => input.Status).Must(status => status is DocumentLimits.StatusDraft or DocumentLimits.StatusPublished).WithMessage(ParishMessages.DocumentStatusInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.DocumentFileRequired)
                .When(input => input.AccessMode is DocumentLimits.AccessModeViewOnly or DocumentLimits.AccessModeViewAndDownload);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentUpdateDTO (update): the identifier and the shared rules; the file is optional (none keeps the files; one adds or
    /// replaces the file of its language).
    /// </summary>
    public class DocumentUpdateDTOValidator: AbstractValidator<DocumentUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the document edit form.
        /// </summary>
        public DocumentUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            Include(new DocumentBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentStatusDTO: the identifier and the status (1 Draft or 2 Published).
    /// </summary>
    public class DocumentStatusDTOValidator: AbstractValidator<DocumentStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the publish and unpublish request.
        /// </summary>
        public DocumentStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            RuleFor(input => input.Status).Must(status => status is DocumentLimits.StatusDraft or DocumentLimits.StatusPublished).WithMessage(ParishMessages.DocumentStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentQueryDTO: the shared paging, search and sort rules, the sort whitelist (updatedAt, title, category, accessMode,
    /// status, publishFrom) and the filters within their values.
    /// </summary>
    public class DocumentQueryDTOValidator: AbstractValidator<DocumentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the document list query.
        /// </summary>
        public DocumentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.SortByUpdatedAt or DocumentLimits.SortByTitle or DocumentLimits.SortByCategory or DocumentLimits.SortByAccessMode or DocumentLimits.SortByStatus or DocumentLimits.SortByPublishFrom)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.DocumentCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.Status).Must(status => status is DocumentLimits.StatusDraft or DocumentLimits.StatusPublished).WithMessage(ParishMessages.DocumentStatusInvalid).When(input => input.Status is not null);
            RuleFor(input => input.AccessMode).Must(mode => mode is DocumentLimits.AccessModeViewOnly or DocumentLimits.AccessModeViewAndDownload or DocumentLimits.AccessModeLink or DocumentLimits.AccessModeOnlineForm).WithMessage(ParishMessages.DocumentAccessModeInvalid)
                .When(input => input.AccessMode is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentActivityQueryDTO: the shared paging, search and sort rules, the sort whitelist (createdAt, userName,
    /// activityType), a positive document and a given activity type of 1 (Preview) or 2 (Download).
    /// </summary>
    public class DocumentActivityQueryDTOValidator: AbstractValidator<DocumentActivityQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the who-viewed list query.
        /// </summary>
        public DocumentActivityQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.ActivitySortByCreatedAt or DocumentLimits.ActivitySortByUserName or DocumentLimits.ActivitySortByActivityType)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.DocumentId).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            RuleFor(input => input.ActivityType).Must(type => type is DocumentLimits.ActivityPreview or DocumentLimits.ActivityDownload).WithMessage(ParishMessages.DocumentActivityTypeInvalid)
                .When(input => input.ActivityType is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentActivityReportQueryDTO: the shared paging, search and sort rules, the sort whitelist (previews, downloads, users,
    /// title, category, lastActivity), both days required, the end on or after the start, at most DocumentLimits.ReportMaxDays days, and a given category positive.
    /// </summary>
    public class DocumentActivityReportQueryDTOValidator: AbstractValidator<DocumentActivityReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the activity report query.
        /// </summary>
        public DocumentActivityReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.ReportSortByPreviews or DocumentLimits.ReportSortByDownloads or DocumentLimits.ReportSortByUsers
                    or DocumentLimits.SortByTitle or DocumentLimits.SortByCategory or DocumentLimits.ReportSortByLastActivity)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.StartDate).NotNull().WithMessage(ParishMessages.DocumentReportStartRequired);
            RuleFor(input => input.EndDate).NotNull().WithMessage(ParishMessages.DocumentReportEndRequired);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(ParishMessages.DocumentReportEndBeforeStart)
                .Must((input, end) => (end!.Value.Date - input.StartDate!.Value.Date).Days < DocumentLimits.ReportMaxDays).WithMessage(ParishMessages.DocumentReportRangeTooLong)
                .When(input => input.StartDate is not null && input.EndDate is not null);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.DocumentCategoryInvalid).When(input => input.CategoryId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for ExpiringDocumentQueryDTO: the shared paging, search and sort rules, the sort whitelist (expireOn, title) and a given
    /// category positive.
    /// </summary>
    public class ExpiringDocumentQueryDTOValidator: AbstractValidator<ExpiringDocumentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the expiring documents query.
        /// </summary>
        public ExpiringDocumentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.ExpiringSortByExpireOn or DocumentLimits.SortByTitle)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.DocumentCategoryInvalid).When(input => input.CategoryId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentFamilyQueryDTO (phase DC3): the shared paging and search rules (the list is always by family name).
    /// </summary>
    public class DocumentFamilyQueryDTOValidator: AbstractValidator<DocumentFamilyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the audience family picker query.
        /// </summary>
        public DocumentFamilyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentFieldMapDTO (phase DC3): a positive document and file, at most 200 rows, each with a field name of 1 to 200
    /// characters and a data key of the catalog (DocumentPersonalisationKeys), each field name once. Whether the names are text fields of the PDF is checked
    /// by the service (422).
    /// </summary>
    public class DocumentFieldMapDTOValidator: AbstractValidator<DocumentFieldMapDTO>
    {
        /// <summary>
        /// Declares the rules of the field map save.
        /// </summary>
        public DocumentFieldMapDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DocumentId).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            RuleFor(input => input.FileId).GreaterThan(0).WithMessage(ParishMessages.DocumentFileChoiceInvalid);
            RuleFor(input => input.Fields).NotNull().WithMessage(ParishMessages.DocumentFieldNameRequired)
                .Must(rows => rows.Count <= DocumentLimits.MaxMappedFields).WithMessage(ParishMessages.DocumentFieldMapTooMany)
                .Must(rows => rows.Select(row => row.FieldName).Distinct(StringComparer.Ordinal).Count() == rows.Count).WithMessage(ParishMessages.DocumentFieldMapDuplicate);
            RuleForEach(input => input.Fields).ChildRules(row =>
            {
                row.RuleFor(item => item.FieldName).NotEmpty().WithMessage(ParishMessages.DocumentFieldNameRequired).MaximumLength(DocumentLimits.FieldNameMaxLength).WithMessage(ParishMessages.DocumentFieldNameTooLong);
                row.RuleFor(item => item.DataKey).Must(key => DocumentPersonalisationKeys.All.Any(entry => entry.Key == key)).WithMessage(ParishMessages.DocumentDataKeyInvalid);
            }).When(input => input.Fields is not null && input.Fields.Count <= DocumentLimits.MaxMappedFields);
        }
    }
}
