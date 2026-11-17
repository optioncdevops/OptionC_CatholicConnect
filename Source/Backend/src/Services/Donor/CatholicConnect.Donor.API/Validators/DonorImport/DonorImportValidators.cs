namespace CatholicConnect.Donor.API.Validators.DonorImport
{
    /// <summary>
    /// FluentValidation validator for DonorImportFileDTO (Upload of Import Donors): a file that is not empty, at most 2 MB, named .xlsx. The
    /// content (a readable workbook with the template headers) is checked by the service.
    /// </summary>
    public class DonorImportFileDTOValidator: AbstractValidator<DonorImportFileDTO>
    {
        /// <summary>
        /// Declares the rules of the workbook upload.
        /// </summary>
        public DonorImportFileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(DonorMessages.ImportFileRequired).Must(file => file is { Length: > 0 }).WithMessage(DonorMessages.ImportFileRequired).Must(file => file is not null && file.Length <= DonorImportLimits.MaxFileBytes).WithMessage(DonorMessages.ImportFileTooLarge).Must(file => file is not null && string.Equals(Path.GetExtension(file.FileName), DonorImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase)).WithMessage(DonorMessages.ImportFileType);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorImportCommitDTO (Save of Import Donors): 1 to 2,000 rows. Every row is checked by the service with
    /// the import rules (the same as the preview).
    /// </summary>
    public class DonorImportCommitDTOValidator: AbstractValidator<DonorImportCommitDTO>
    {
        /// <summary>
        /// Declares the rules of an import commit.
        /// </summary>
        public DonorImportCommitDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Rows).NotNull().WithMessage(DonorMessages.ImportNoRows).Must(rows => rows.Count > 0).WithMessage(DonorMessages.ImportNoRows).Must(rows => rows.Count <= DonorImportLimits.MaxDataRows).WithMessage(DonorMessages.ImportTooManyRows);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorImportQueryDTO (the revert list): the shared paging, search and sort rules.
    /// </summary>
    public class DonorImportQueryDTOValidator: AbstractValidator<DonorImportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the revert list query.
        /// </summary>
        public DonorImportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
