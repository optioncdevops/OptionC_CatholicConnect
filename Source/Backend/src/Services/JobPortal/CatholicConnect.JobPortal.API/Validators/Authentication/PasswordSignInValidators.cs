namespace CatholicConnect.JobPortal.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO (and the e-mail of the sign-in body): the e-mail is required, at most AuthenticationLimits.EmailMaxLength
    /// characters, printable ASCII only (AuthenticationLimits.EmailPrintableAsciiPattern, so a control or look-alike character never reaches the lookup or the
    /// lockout) and a valid address. A valid address always gets the same neutral answer.
    /// </summary>
    public class ForgotPasswordDTOValidator: AbstractValidator<ForgotPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the e-mail.
        /// </summary>
        public ForgotPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(JobPortalMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(JobPortalMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPrintableAsciiPattern).WithMessage(JobPortalMessages.EmailInvalid).EmailAddress().WithMessage(JobPortalMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PasswordSignInDTO: the e-mail rules of ForgotPasswordDTOValidator, and a password that is given and at most
    /// AuthenticationLimits.PasswordMaxLength characters. The strength rule is not applied at sign-in, so an older password still signs in.
    /// </summary>
    public class PasswordSignInDTOValidator: AbstractValidator<PasswordSignInDTO>
    {
        /// <summary>
        /// Declares the rules of the sign-in body.
        /// </summary>
        public PasswordSignInDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ForgotPasswordDTOValidator());
            RuleFor(input => input.Password).NotEmpty().WithMessage(JobPortalMessages.PasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(JobPortalMessages.PasswordTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ResetPasswordDTO: the token of the reset link is given and not longer than any real token (the token itself is checked by
    /// the procedure; a 400 does not consume it), and the new password follows the parish site's rule (AuthenticationLimits: 8 to 40 characters with a
    /// lower-case letter, an upper-case letter, a digit and a special character).
    /// </summary>
    public class ResetPasswordDTOValidator: AbstractValidator<ResetPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the reset body.
        /// </summary>
        public ResetPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Token).NotEmpty().WithMessage(JobPortalMessages.ResetTokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(JobPortalMessages.ResetTokenTooLong);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(JobPortalMessages.NewPasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(JobPortalMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(JobPortalMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(JobPortalMessages.NewPasswordWeak);
        }
    }
}
