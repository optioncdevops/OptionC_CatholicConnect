namespace CatholicConnect.Parish.API.Validators.Newsletter
{
    /// <summary>
    /// FluentValidation validator for NewsletterBaseDTO: the name required and within its column, Date From required, Date To not before it, and a given file at
    /// most 5 MB with a file name that fits its column and a PDF, JPEG or PNG extension. Whether the file's bytes carry a PDF, JPEG or PNG signature is checked
    /// by the service (422), whether the name is free in the parish by the procedure.
    /// </summary>
    public class NewsletterBaseDTOValidator: AbstractValidator<NewsletterBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the newsletter forms.
        /// </summary>
        public NewsletterBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.NewsletterNameRequired).MaximumLength(NewsletterLimits.NameMaxLength).WithMessage(ParishMessages.NewsletterNameTooLong);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(ParishMessages.NewsletterDateFromRequired);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.NewsletterDateToBeforeDateFrom).When(input => input.DateFrom is not null && input.DateTo is not null);
            RuleFor(input => input.File).Must(file => file is not null && file.Length <= NewsletterLimits.MaxFileBytes).WithMessage(ParishMessages.NewsletterFileTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= NewsletterLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.NewsletterFileNameTooLong)
                .Must(file =>
                {
                    string extension = file is null ? string.Empty : Path.GetExtension(file.FileName);
                    return string.Equals(extension, MeetingLimits.PdfExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                }).WithMessage(ParishMessages.NewsletterFileInvalid)
                .When(input => input.File is { Length: > 0 });
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterDTO (add): the shared rules and the file required.
    /// </summary>
    public class NewsletterDTOValidator: AbstractValidator<NewsletterDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public NewsletterDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsletterBaseDTOValidator());
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.NewsletterFileRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterUpdateDTO (update): the shared rules and the identifier; the file is optional (none keeps the current file).
    /// </summary>
    public class NewsletterUpdateDTOValidator: AbstractValidator<NewsletterUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public NewsletterUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsletterBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.NewsletterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterQueryDTO: the shared paging, search and sort rules, the sort whitelist (dateFrom, name), and the optional range:
    /// both days or neither, the last not before the first, at most NewsletterLimits.RangeMaxDays days counted inclusively.
    /// </summary>
    public class NewsletterQueryDTOValidator: AbstractValidator<NewsletterQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public NewsletterQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is NewsletterLimits.SortByDateFrom or NewsletterLimits.SortByName).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.FromDate).NotNull().WithMessage(ParishMessages.NewsletterRangeIncomplete).When(input => input.ToDate is not null);
            RuleFor(input => input.ToDate).NotNull().WithMessage(ParishMessages.NewsletterRangeIncomplete).When(input => input.FromDate is not null);
            RuleFor(input => input.ToDate).GreaterThanOrEqualTo(input => input.FromDate).WithMessage(ParishMessages.NewsletterDateToBeforeDateFrom)
                .Must((input, to) => to is DateTime last && input.FromDate is DateTime first && (last - first).TotalDays < NewsletterLimits.RangeMaxDays).WithMessage(ParishMessages.NewsletterRangeTooLong)
                .When(input => input.FromDate is not null && input.ToDate is not null);
        }
    }
}
