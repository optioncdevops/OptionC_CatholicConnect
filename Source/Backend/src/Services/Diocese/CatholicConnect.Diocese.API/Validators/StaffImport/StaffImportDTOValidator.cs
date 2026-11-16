namespace CatholicConnect.Diocese.API.Validators.StaffImport
{
    /// <summary>
    /// FluentValidation validator for StaffImportDTO (the uploaded workbook): a file is present, not empty, at most 2 MB and named .xlsx. What is inside the workbook (zip signature, headings, rows)
    /// is checked by the service, which answers 422 for a file that is the wrong kind of file.
    /// </summary>
    public class StaffImportDTOValidator: AbstractValidator<StaffImportDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public StaffImportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(DioceseMessages.ImportFileRequired).Must(file => file is { Length: > 0 }).WithMessage(DioceseMessages.ImportFileEmpty).Must(file => file is { Length: <= StaffImportLimits.MaxFileBytes }).WithMessage(DioceseMessages.ImportFileTooLarge).Must(file => file is not null && file.FileName.EndsWith(StaffImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase)).WithMessage(DioceseMessages.ImportFileType);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffImportCommitDTO: the file rules of StaffImportDTOValidator and the rules of the default password (required, 8 to 40 characters, a lower-case letter, an
    /// upper-case letter, a digit and a special character, typed twice). The password is never put into a message.
    /// </summary>
    public class StaffImportCommitDTOValidator: AbstractValidator<StaffImportCommitDTO>
    {
        /// <summary>
        /// Declares the rules of the commit: the upload rules and the default password.
        /// </summary>
        public StaffImportCommitDTOValidator()
        {
            Include(new StaffImportDTOValidator());
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DefaultPassword).NotEmpty().WithMessage(DioceseMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.DefaultPassword).WithMessage(DioceseMessages.PasswordsDoNotMatch);
        }
    }
}
