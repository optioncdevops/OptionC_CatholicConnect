namespace CatholicConnect.ParishAcutis.API.Validators.PasswordReset
{
    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO in the ParishAcutis microservice: the e-mail is required, at most 255 characters and a valid address.
    /// An invalid address is refused with 400 before the action; a valid one always gets the same neutral answer.
    /// </summary>
    public class ForgotPasswordDTOValidator: AbstractValidator<ForgotPasswordDTO>
    {
        /// <summary>
        /// Initializes the rules of the forgot-password body.
        /// </summary>
        public ForgotPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid);
        }
    }
}
