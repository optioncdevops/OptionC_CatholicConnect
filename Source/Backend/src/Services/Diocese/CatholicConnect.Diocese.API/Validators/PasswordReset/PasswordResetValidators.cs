namespace CatholicConnect.Diocese.API.Validators.PasswordReset
{
    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO in the Diocese microservice: the e-mail is required, at most 255 characters and a valid address.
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
            RuleFor(input => input.Email).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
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
            RuleFor(input => input.Token).NotEmpty().WithMessage(DioceseMessages.ResetTokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(DioceseMessages.ResetTokenTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ResetPasswordDTO in the Diocese microservice: the token rules and the same password rules as ChangePasswordDTOValidator (8 to 40 characters with a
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
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(DioceseMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(DioceseMessages.PasswordsDoNotMatch);
        }
    }
}
