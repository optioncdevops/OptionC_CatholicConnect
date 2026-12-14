namespace CatholicConnect.Parish.API.Validators.DocumentForm
{
    /// <summary>
    /// FluentValidation validator for DocumentFormFieldDTO (phase DC3): a given id positive, the label (1 to 150), the type (1 to 9), the options (2 to 20
    /// distinct options of 1 to 100 characters for a Single or Multiple Choice field, none otherwise), the help text (at most 300) and the display order
    /// (0 to 999).
    /// </summary>
    public class DocumentFormFieldDTOValidator: AbstractValidator<DocumentFormFieldDTO>
    {
        /// <summary>
        /// Declares the rules of one field of the field editor.
        /// </summary>
        public DocumentFormFieldDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DocumentFormFieldInvalid).When(input => input.Id is not null);
            RuleFor(input => input.Label).NotEmpty().WithMessage(ParishMessages.DocumentFormLabelRequired).Must(label => label.Trim().Length > 0).WithMessage(ParishMessages.DocumentFormLabelRequired)
                .MaximumLength(DocumentFormLimits.LabelMaxLength).WithMessage(ParishMessages.DocumentFormLabelTooLong);
            RuleFor(input => input.FieldType).InclusiveBetween(DocumentFormLimits.FieldText, DocumentFormLimits.FieldYesNo).WithMessage(ParishMessages.DocumentFormFieldTypeInvalid);
            RuleFor(input => input.Options).NotNull().WithMessage(ParishMessages.DocumentFormOptionsRequired)
                .Must(options => options.Count is >= DocumentFormLimits.MinOptions and <= DocumentFormLimits.MaxOptions).WithMessage(ParishMessages.DocumentFormOptionsRequired)
                .Must(options => options.TrueForAll(option => !string.IsNullOrWhiteSpace(option) && option.Trim().Length <= DocumentFormLimits.OptionMaxLength)).WithMessage(ParishMessages.DocumentFormOptionInvalid)
                .Must(options => options.Select(option => option.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == options.Count).WithMessage(ParishMessages.DocumentFormOptionsDuplicate)
                .When(input => input.FieldType is DocumentFormLimits.FieldSingleChoice or DocumentFormLimits.FieldMultipleChoice);
            RuleFor(input => input.Options).Must(options => options is null || options.Count == 0).WithMessage(ParishMessages.DocumentFormOptionsNotAllowed)
                .When(input => input.FieldType is not (DocumentFormLimits.FieldSingleChoice or DocumentFormLimits.FieldMultipleChoice));
            RuleFor(input => input.HelpText).MaximumLength(DocumentFormLimits.HelpTextMaxLength).WithMessage(ParishMessages.DocumentFormHelpTextTooLong);
            RuleFor(input => input.SortOrder).InclusiveBetween(0, DocumentFormLimits.SortOrderMax).WithMessage(ParishMessages.DocumentFormSortOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentFormDTO (phase DC3): a positive document, at most 80 rows of which at most 40 active, each existing field once,
    /// and every row valid. Whether the ids belong to the form, an answered field keeps its type and a published form keeps an active field are rules of the
    /// procedure (422).
    /// </summary>
    public class DocumentFormDTOValidator: AbstractValidator<DocumentFormDTO>
    {
        /// <summary>
        /// Declares the rules of the field editor save.
        /// </summary>
        public DocumentFormDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DocumentId).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            RuleFor(input => input.Fields).NotNull().WithMessage(ParishMessages.DocumentFormFieldInvalid)
                .Must(fields => fields.Count <= DocumentFormLimits.MaxFieldRows).WithMessage(ParishMessages.DocumentFormFieldRowsTooMany)
                .Must(fields => fields.Count(field => field.IsActive) <= DocumentFormLimits.MaxFields).WithMessage(ParishMessages.DocumentFormFieldsTooMany)
                .Must(fields => fields.Where(field => field.Id is not null).Select(field => field.Id).Distinct().Count() == fields.Count(field => field.Id is not null)).WithMessage(ParishMessages.DocumentFormFieldDuplicate);
            RuleForEach(input => input.Fields).SetValidator(new DocumentFormFieldDTOValidator()).When(input => input.Fields is not null && input.Fields.Count <= DocumentFormLimits.MaxFieldRows);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentFormSubmissionQueryDTO (phase DC3): a positive document, the shared paging, search and sort rules, the sort
    /// whitelist (submittedAt, userName, familyName, status) and a given status 1 New or 2 Reviewed.
    /// </summary>
    public class DocumentFormSubmissionQueryDTOValidator: AbstractValidator<DocumentFormSubmissionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the submissions query and export.
        /// </summary>
        public DocumentFormSubmissionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DocumentId).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentFormLimits.SortBySubmittedAt or DocumentFormLimits.SortByUserName or DocumentFormLimits.SortByFamilyName or DocumentFormLimits.SortByStatus)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.Status).Must(status => status is DocumentFormLimits.StatusNew or DocumentFormLimits.StatusReviewed).WithMessage(ParishMessages.DocumentFormStatusInvalid).When(input => input.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for DocumentFormReviewDTO (phase DC3): a positive submission.
    /// </summary>
    public class DocumentFormReviewDTOValidator: AbstractValidator<DocumentFormReviewDTO>
    {
        /// <summary>
        /// Declares the rules of the review request.
        /// </summary>
        public DocumentFormReviewDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DocumentFormSubmissionInvalid);
        }
    }
}
