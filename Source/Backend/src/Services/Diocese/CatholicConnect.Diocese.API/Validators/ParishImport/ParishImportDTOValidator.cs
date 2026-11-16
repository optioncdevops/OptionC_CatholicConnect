namespace CatholicConnect.Diocese.API.Validators.ParishImport
{
    /// <summary>
    /// FluentValidation validator for ParishImportDTO (the uploaded workbook): a file is present, not empty, at most 2 MB and named .xlsx. What is inside the workbook (zip
    /// signature, headings, rows) is checked by the service, which answers 422 for a file that is the wrong kind of file.
    /// </summary>
    public class ParishImportDTOValidator: AbstractValidator<ParishImportDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ParishImportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(DioceseMessages.ImportFileRequired).Must(file => file is { Length: > 0 }).WithMessage(DioceseMessages.ImportFileEmpty).Must(file => file is { Length: <= ParishImportLimits.MaxFileBytes }).WithMessage(DioceseMessages.ImportFileTooLarge).Must(file => file is not null && file.FileName.EndsWith(ParishImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase)).WithMessage(DioceseMessages.ImportFileType);
        }
    }
}
