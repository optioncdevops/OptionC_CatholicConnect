namespace CatholicConnect.ParishAcutis.API.Validators.Authentication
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
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong);
        }
    }
}
