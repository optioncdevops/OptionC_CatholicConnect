namespace CatholicConnect.JobPortal.API.Validators.Resume
{
    /// <summary>
    /// FluentValidation validator for ResumeUploadDTO (Upload Résumé, PHASE.md D3-7): a file that is not empty and a display name (sent, or the file name without
    /// its extension) of 1 to ResumeLimits.NameMaxLength characters without a character a file name cannot have, a control character or a Unicode format
    /// character (such as a right-to-left override that would fake the extension of the download name). The size (413) and the type by content (415) are
    /// checked by ResumeService, so that they answer their own status codes.
    /// </summary>
    public class ResumeUploadDTOValidator: AbstractValidator<ResumeUploadDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ResumeUploadDTOValidator()
        {
            RuleFor(input => input.File).Must(file => file is not null && file.Length > 0).WithMessage(JobPortalMessages.ResumeFileRequired);
            RuleFor(input => input.DisplayName()).NotEmpty().WithMessage(JobPortalMessages.ResumeNameRequired).OverridePropertyName(nameof(ResumeUploadDTO.Name)).When(input => input.File is not null && input.File.Length > 0);
            RuleFor(input => input.DisplayName()).Must(name => name.Length <= ResumeLimits.NameMaxLength && name.AsSpan().IndexOfAny(ResumeLimits.NameForbiddenSearch) < 0 && !name.Any(character => char.IsControl(character) || char.GetUnicodeCategory(character) == UnicodeCategory.Format)).WithMessage(JobPortalMessages.ResumeNameInvalid).OverridePropertyName(nameof(ResumeUploadDTO.Name)).When(input => input.File is not null && input.File.Length > 0 && input.DisplayName().Length > 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for ResumeRenameDTO (Rename of My Résumés): a résumé id above 0 and a name of 1 to ResumeLimits.NameMaxLength characters without a
    /// character a file name cannot have, a control character or a Unicode format character. Whether the résumé is the account's is the procedure's rule (404).
    /// </summary>
    public class ResumeRenameDTOValidator: AbstractValidator<ResumeRenameDTO>
    {
        /// <summary>
        /// Declares the rules of the rename.
        /// </summary>
        public ResumeRenameDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.ResumeIdRequired);
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(JobPortalMessages.ResumeNameRequired);
            RuleFor(input => input.Name).Must(name => name!.Trim().Length <= ResumeLimits.NameMaxLength && name.AsSpan().IndexOfAny(ResumeLimits.NameForbiddenSearch) < 0 && !name.Any(character => char.IsControl(character) || char.GetUnicodeCategory(character) == UnicodeCategory.Format)).WithMessage(JobPortalMessages.ResumeNameInvalid).When(input => !string.IsNullOrWhiteSpace(input.Name));
        }
    }
}
