namespace CatholicConnect.ParishAcutis.API.Validators.Authentication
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
            RuleFor(input => input.CurrentPassword).NotEmpty().WithMessage(ParishAcutisMessages.CurrentPasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(ParishAcutisMessages.PasswordsDoNotMatch);
        }
    }
}
