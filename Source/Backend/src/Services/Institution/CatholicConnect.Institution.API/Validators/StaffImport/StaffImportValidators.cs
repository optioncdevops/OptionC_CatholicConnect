namespace CatholicConnect.Institution.API.Validators.StaffImport
{
    /// <summary>
    /// FluentValidation validator for StaffImportDTO: the workbook is required (the service checks the rest of the file).
    /// </summary>
    public class StaffImportDTOValidator: AbstractValidator<StaffImportDTO>
    {
        /// <summary>
        /// Declares the rules of the import upload.
        /// </summary>
        public StaffImportDTOValidator()
        {
            RuleFor(input => input.File).NotNull().WithMessage(DPCommonMessages.ImportFileRequired);
        }
    }
}
