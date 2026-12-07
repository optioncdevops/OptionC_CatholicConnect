namespace CatholicConnect.Event.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO: an e-mail address is required, at most 255 characters and well formed.
    /// </summary>
    public class ForgotPasswordDTOValidator: AbstractValidator<ForgotPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the forgot-password form.
        /// </summary>
        public ForgotPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailAddressMaxLength).WithMessage(EventMessages.EmailTooLong).EmailAddress().WithMessage(EventMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ResetPasswordDTO: a token of at most 256 characters; the new password follows the legacy portal's rule
    /// (8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character) and is typed twice.
    /// </summary>
    public class ResetPasswordDTOValidator: AbstractValidator<ResetPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the reset-password form.
        /// </summary>
        public ResetPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Token).NotEmpty().WithMessage(EventMessages.TokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(EventMessages.TokenTooLong);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(EventMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(EventMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(EventMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(EventMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(EventMessages.PasswordsDoNotMatch);
        }
    }
}
