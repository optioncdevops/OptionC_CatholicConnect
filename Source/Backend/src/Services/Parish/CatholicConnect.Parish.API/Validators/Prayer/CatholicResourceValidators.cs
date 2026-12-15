namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for CatholicResourceQueryDTO: the shared paging rules and a sort column of the whitelist.
    /// </summary>
    public class CatholicResourceQueryDTOValidator: AbstractValidator<CatholicResourceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CatholicResourceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is PrayerContentLimits.SortBySortOrder or PrayerContentLimits.SortByTitle or PrayerContentLimits.SortByKind).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for CatholicResourceBaseDTO: a kind of 1 or 2, the title required, the texts and the address within their columns and a sort order that fits the column.
    /// </summary>
    public class CatholicResourceBaseDTOValidator: AbstractValidator<CatholicResourceBaseDTO>
    {
        /// <summary>
        /// Declares the rules shared by every resource save.
        /// </summary>
        public CatholicResourceBaseDTOValidator()
        {
            RuleFor(input => input.Kind).InclusiveBetween(1, PrayerContentLimits.ResourceKindMax).WithMessage(ParishMessages.ResourceKindInvalid);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ContentTitleRequired).MaximumLength(PrayerContentLimits.ShortTitleMaxLength).WithMessage(ParishMessages.ContentShortTitleTooLong);
            RuleFor(input => input.Description).MaximumLength(PrayerContentLimits.DescriptionMaxLength).WithMessage(ParishMessages.ContentDescriptionTooLong);
            RuleFor(input => input.Url).Cascade(CascadeMode.Stop).MaximumLength(PrayerContentLimits.UrlMaxLength).WithMessage(ParishMessages.ContentUrlTooLong).Must(PrayerContentUrlRule.IsEmptyOrWebAddress).WithMessage(ParishMessages.ResourceLinkInvalid);
            RuleFor(input => input.SortOrder).InclusiveBetween(short.MinValue, short.MaxValue).WithMessage(ParishMessages.ContentSortOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CatholicResourceDTO: the shared rules and an identifier that is not negative.
    /// </summary>
    public class CatholicResourceDTOValidator: AbstractValidator<CatholicResourceDTO>
    {
        /// <summary>
        /// Declares the rules of the resource save.
        /// </summary>
        public CatholicResourceDTOValidator()
        {
            Include(new CatholicResourceBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.CatholicResourceNotFound);
        }
    }

    /// <summary>
    /// FluentValidation validator for CatholicResourceFileDTO: a positive resource and one file of at most 10 MB with a name that fits its column and a PDF, PNG or JPEG
    /// extension. Whether the bytes carry a PDF, PNG or JPEG signature is checked by the service (422), whether the resource is the parish's by the procedure (404).
    /// </summary>
    public class CatholicResourceFileDTOValidator: AbstractValidator<CatholicResourceFileDTO>
    {
        /// <summary>
        /// Declares the rules of the resource file upload.
        /// </summary>
        public CatholicResourceFileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CatholicResourceNotFound);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.CatholicResourceFileRequired)
                .Must(file => file is not null && file.Length <= PrayerContentLimits.ResourceFileMaxBytes).WithMessage(ParishMessages.CatholicResourceFileTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= PrayerContentLimits.ResourceFileNameMaxLength).WithMessage(ParishMessages.CatholicResourceFileNameTooLong)
                .Must(file =>
                {
                    string extension = file is null ? string.Empty : Path.GetExtension(file.FileName);
                    return string.Equals(extension, MeetingLimits.PdfExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase);
                }).WithMessage(ParishMessages.CatholicResourceFileInvalid);
        }
    }
}
