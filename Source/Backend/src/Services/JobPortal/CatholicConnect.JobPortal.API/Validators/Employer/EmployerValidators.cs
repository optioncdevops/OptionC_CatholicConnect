namespace CatholicConnect.JobPortal.API.Validators.Employer
{
    /// <summary>
    /// FluentValidation validator for EmployerDTO (Employer Profile): the about text of at most 20,000 characters including formatting, and an optional website
    /// that is an absolute https address of at most 255 characters.
    /// </summary>
    public class EmployerDTOValidator: AbstractValidator<EmployerDTO>
    {
        /// <summary>
        /// Declares the rules of the profile form.
        /// </summary>
        public EmployerDTOValidator()
        {
            RuleFor(input => input.About).MaximumLength(EmployerLimits.AboutMaxLength).WithMessage(JobPortalMessages.AboutTooLong);
            RuleFor(input => input.Website).Must(url => url is not null && url.Trim().Length <= EmployerLimits.WebsiteMaxLength && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps).WithMessage(JobPortalMessages.WebsiteInvalid).When(input => !string.IsNullOrWhiteSpace(input.Website));
        }
    }

    /// <summary>
    /// FluentValidation validator for EmployerLogoDTO (Upload Logo, JP-D21): a JPEG, PNG or WebP image of at most 2 MB (UploadImageValidator).
    /// </summary>
    public class EmployerLogoDTOValidator: AbstractValidator<EmployerLogoDTO>
    {
        /// <summary>
        /// Declares the rule of the logo upload.
        /// </summary>
        public EmployerLogoDTOValidator()
        {
            RuleFor(input => input.File).Cascade(CascadeMode.Stop).NotNull().WithMessage(JobPortalMessages.ImageInvalid).SetValidator(new UploadImageValidator()!);
        }
    }
}
