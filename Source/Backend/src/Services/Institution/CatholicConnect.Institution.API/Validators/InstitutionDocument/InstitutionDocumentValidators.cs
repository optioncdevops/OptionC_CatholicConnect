namespace CatholicConnect.Institution.API.Validators.InstitutionDocument
{
    /// <summary>
    /// FluentValidation validator for InstitutionDocumentFieldsDTO (the described fields of the upload and the edit): a type is chosen, the title is required and at most 200
    /// characters, the notes at most 500, and the expiry date is not before the issue date. Whether the type is active is a rule of the procedure (-6).
    /// </summary>
    public class InstitutionDocumentFieldsDTOValidator: AbstractValidator<InstitutionDocumentFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the described fields.
        /// </summary>
        public InstitutionDocumentFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DocumentTypeId).GreaterThan(0).WithMessage(InstitutionDocumentMessages.DocumentTypeRequired);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(InstitutionDocumentMessages.TitleRequired).MaximumLength(InstitutionDocumentLimits.TitleMaxLength).WithMessage(InstitutionDocumentMessages.TitleTooLong);
            RuleFor(input => input.Notes).MaximumLength(InstitutionDocumentLimits.NotesMaxLength).WithMessage(InstitutionDocumentMessages.NotesTooLong);
            RuleFor(input => input.ValidTo).GreaterThanOrEqualTo(input => input.DocumentDate).WithMessage(InstitutionDocumentMessages.ValidToBeforeDate).When(input => input.ValidTo.HasValue && input.DocumentDate.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionDocumentDTO (the Upload Document page): the described fields, and one file that is present, at most 5 MB, has a client name
    /// that fits the column and is a PDF, JPEG or PNG by its extension AND its first bytes. The client's name is only shown, never used as a path.
    /// </summary>
    public class InstitutionDocumentDTOValidator: AbstractValidator<InstitutionDocumentDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public InstitutionDocumentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstitutionDocumentFieldsDTOValidator());
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(InstitutionDocumentMessages.FileRequired)
                .Must(file => file is not null && file.Length <= InstitutionDocumentLimits.MaxBytes).WithMessage(InstitutionDocumentMessages.FileTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= InstitutionDocumentLimits.FileNameMaxLength).WithMessage(InstitutionDocumentMessages.FileNameTooLong)
                .Must(file =>
                {
                    if (file is null)
                    {
                        return false;
                    }

                    byte[] header = new byte[CongregationLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    return CongregationLimits.DocumentContentType(file.FileName, header.AsSpan(0, read)) is not null;
                }).WithMessage(InstitutionDocumentMessages.FileInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionDocumentUpdateDTO (the Edit Document page): a document is given, then the described fields.
    /// </summary>
    public class InstitutionDocumentUpdateDTOValidator: AbstractValidator<InstitutionDocumentUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit.
        /// </summary>
        public InstitutionDocumentUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(InstitutionDocumentMessages.DocumentRequired);
            Include(new InstitutionDocumentFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionDocumentQueryDTO (the Documents list): the shared paging rules, a positive type filter when given and a sort column of the
    /// whitelist (type, title, documentDate, validTo, uploadedAt).
    /// </summary>
    public class InstitutionDocumentQueryDTOValidator: AbstractValidator<InstitutionDocumentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public InstitutionDocumentQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DocumentTypeId).GreaterThan(0).WithMessage(InstitutionDocumentMessages.DocumentTypeInvalid).When(input => input.DocumentTypeId.HasValue);
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is InstitutionDocumentLimits.SortByType or InstitutionDocumentLimits.SortByTitle or InstitutionDocumentLimits.SortByDocumentDate or InstitutionDocumentLimits.SortByValidTo or InstitutionDocumentLimits.SortByUploadedAt).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
