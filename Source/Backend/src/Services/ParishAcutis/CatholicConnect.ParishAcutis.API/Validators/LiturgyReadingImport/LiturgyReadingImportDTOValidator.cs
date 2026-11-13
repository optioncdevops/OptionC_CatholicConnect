namespace CatholicConnect.ParishAcutis.API.Validators.LiturgyReadingImport
{
    /// <summary>
    /// FluentValidation validator for LiturgyReadingImportDTO (the upload of the import validate and commit actions): a file is present, not empty, at most 2 MB and named *.xlsx. Whether the
    /// content is a real workbook with the template headings, and every cell of it, is checked by LiturgyReadingImportService (it must read the file to know).
    /// </summary>
    public class LiturgyReadingImportDTOValidator: AbstractValidator<LiturgyReadingImportDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public LiturgyReadingImportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(ParishAcutisMessages.ImportFileRequired).Must(file => file is { Length: > 0 }).WithMessage(ParishAcutisMessages.ImportFileEmpty).Must(file => file is { Length: <= LiturgyReadingImportLimits.MaxFileBytes }).WithMessage(ParishAcutisMessages.ImportFileTooLarge).Must(file => file is not null && file.FileName.EndsWith(LiturgyReadingImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase)).WithMessage(ParishAcutisMessages.ImportFileType);
        }
    }
}
