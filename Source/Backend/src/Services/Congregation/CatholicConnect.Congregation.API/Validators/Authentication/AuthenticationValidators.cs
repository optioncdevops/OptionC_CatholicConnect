namespace CatholicConnect.Congregation.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for SignInDTO: an e-mail address and a password are required. No strength rule here, so accounts with
    /// older passwords can still sign in; the strength rule applies when a password is set (ChangePasswordDTOValidator).
    /// </summary>
    public class SignInDTOValidator: AbstractValidator<SignInDTO>
    {
        /// <summary>
        /// Declares the rules of the sign-in form.
        /// </summary>
        public SignInDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(CongregationMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(CongregationMessages.EmailTooLong).EmailAddress().WithMessage(CongregationMessages.EmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(CongregationMessages.PasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(CongregationMessages.PasswordTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChangePasswordDTO: the current password is required; the new password follows the legacy portal's
    /// rule (8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character) and is typed twice.
    /// </summary>
    public class ChangePasswordDTOValidator: AbstractValidator<ChangePasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the change password form.
        /// </summary>
        public ChangePasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CurrentPassword).NotEmpty().WithMessage(CongregationMessages.CurrentPasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(CongregationMessages.PasswordTooLong);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(CongregationMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(CongregationMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(CongregationMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(CongregationMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(CongregationMessages.PasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO in the Congregation microservice: the e-mail is required, at most 255 characters and a valid address.
    /// An invalid address is refused with 400 before the action; a valid one always gets the same neutral answer.
    /// </summary>
    public class ForgotPasswordDTOValidator: AbstractValidator<ForgotPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the forgot-password body.
        /// </summary>
        public ForgotPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(CongregationMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(CongregationMessages.EmailTooLong).EmailAddress().WithMessage(CongregationMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ResetTokenDTO (the base of the reset body): the token of the reset link is given and not longer than any real token. The token itself is checked
    /// by the procedure; a 400 does not consume it.
    /// </summary>
    public class ResetTokenDTOValidator: AbstractValidator<ResetTokenDTO>
    {
        /// <summary>
        /// Declares the rules of the token.
        /// </summary>
        public ResetTokenDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Token).NotEmpty().WithMessage(CongregationMessages.ResetTokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(CongregationMessages.ResetTokenTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ResetPasswordDTO in the Congregation microservice: the token rules and the same password rules as ChangePasswordDTOValidator (8 to 40 characters with a
    /// lower-case letter, an upper-case letter, a digit and a special character, typed twice).
    /// </summary>
    public class ResetPasswordDTOValidator: AbstractValidator<ResetPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the reset-password body.
        /// </summary>
        public ResetPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ResetTokenDTOValidator());
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(CongregationMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(CongregationMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(CongregationMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(CongregationMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(CongregationMessages.PasswordsDoNotMatch);
        }
    }
}
