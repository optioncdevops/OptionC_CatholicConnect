namespace CatholicConnect.Event.API.Validators.Authentication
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
            RuleFor(input => input.CurrentPassword).NotEmpty().WithMessage(EventMessages.CurrentPasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(EventMessages.PasswordTooLong);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(EventMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(EventMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(EventMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(EventMessages.NewPasswordWeak).NotEqual(input => input.CurrentPassword, StringComparer.Ordinal).WithMessage(EventMessages.NewPasswordSameAsCurrent);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(EventMessages.PasswordsDoNotMatch);
        }
    }
}
