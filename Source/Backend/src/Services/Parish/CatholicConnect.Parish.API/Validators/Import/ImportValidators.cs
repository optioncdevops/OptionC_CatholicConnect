namespace CatholicConnect.Parish.API.Validators.Import
{
    /// <summary>
    /// FluentValidation validator for ImportFileDTO (the upload of the staff and the families imports): one file, at most ImportLimits.FileMaxBytes, a name of at
    /// most ImportLimits.FileNameMaxLength characters, an .xlsx workbook by its extension and its zip signature. Whether the workbook is the template and how
    /// many rows it holds are checked by the service; every row is checked by the procedure.
    /// </summary>
    public class ImportFileDTOValidator: AbstractValidator<ImportFileDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ImportFileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(ParishMessages.ImportFileRequired).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.ImportFileRequired)
                .Must(file => file is not null && file.Length <= ImportLimits.FileMaxBytes).WithMessage(ParishMessages.ImportFileTooLarge)
                .Must(file => file is not null && file.FileName.Length <= ImportLimits.FileNameMaxLength).WithMessage(ParishMessages.ImportFileNameTooLong)
                .Must(file =>
                {
                    if (file is null || !string.Equals(Path.GetExtension(file.FileName), ImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    Span<byte> header = stackalloc byte[ImportLimits.SignatureLength];
                    using var stream = file.OpenReadStream();
                    int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                    return header[..read].StartsWith(ImportLimits.ZipSignature);
                }).WithMessage(ParishMessages.ImportFileInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for ImportRowQueryDTO: the shared paging, search and sort rules; the error filter is a nullable flag.
    /// </summary>
    public class ImportRowQueryDTOValidator: AbstractValidator<ImportRowQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the row query.
        /// </summary>
        public ImportRowQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ImportConfirmDTO: the pending upload the user reviewed. Whether it is still the pending upload is a business rule of the
    /// procedure.
    /// </summary>
    public class ImportConfirmDTOValidator: AbstractValidator<ImportConfirmDTO>
    {
        /// <summary>
        /// Declares the rules of the confirm.
        /// </summary>
        public ImportConfirmDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.BatchId).GreaterThan(0).WithMessage(ParishMessages.ImportBatchInvalid);
        }
    }
}
