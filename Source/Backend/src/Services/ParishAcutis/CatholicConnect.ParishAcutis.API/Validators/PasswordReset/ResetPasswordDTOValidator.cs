namespace CatholicConnect.ParishAcutis.API.Validators.PasswordReset
{
    /// <summary>
    /// FluentValidation validator for ResetPasswordDTO in the ParishAcutis microservice: the token rules of ValidateResetTokenDTOValidator and the same password rules as
    /// ChangePasswordDTOValidator (8 to 40 characters with a lower-case letter, an upper-case letter, a digit and a special character, typed twice).
    /// </summary>
    public class ResetPasswordDTOValidator: AbstractValidator<ResetPasswordDTO>
    {
        /// <summary>
        /// Initializes the rules of the reset-password body.
        /// </summary>
        public ResetPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ValidateResetTokenDTOValidator());
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(ParishAcutisMessages.PasswordsDoNotMatch);
        }
    }
}
