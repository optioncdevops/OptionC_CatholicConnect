namespace CatholicConnect.Diocese.API.Validators.VicariateImport
{
    /// <summary>
    /// FluentValidation validator for VicariateImportDTO (the uploaded workbook): a file is present, not empty, at most 2 MB and named .xlsx. What is inside the workbook (zip
    /// signature, headings, rows) is checked by the service, which answers 422 for a file that is the wrong kind of file.
    /// </summary>
    public class VicariateImportDTOValidator: AbstractValidator<VicariateImportDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public VicariateImportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(DioceseMessages.ImportFileRequired).Must(file => file is { Length: > 0 }).WithMessage(DioceseMessages.ImportFileEmpty).Must(file => file is { Length: <= VicariateImportLimits.MaxFileBytes }).WithMessage(DioceseMessages.ImportFileTooLarge).Must(file => file is not null && file.FileName.EndsWith(VicariateImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase)).WithMessage(DioceseMessages.ImportFileType);
        }
    }
}
