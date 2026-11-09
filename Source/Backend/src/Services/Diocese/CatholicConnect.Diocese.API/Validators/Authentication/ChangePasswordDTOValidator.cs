namespace CatholicConnect.Diocese.API.Validators.Authentication
{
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
            RuleFor(input => input.CurrentPassword).NotEmpty().WithMessage(DioceseMessages.CurrentPasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(DioceseMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(DioceseMessages.PasswordsDoNotMatch);
        }
    }
}
