namespace CatholicConnect.ParishAcutis.API.Validators.PasswordReset
{
    /// <summary>
    /// FluentValidation validator for ValidateResetTokenDTO in the ParishAcutis microservice: the token is required and not longer than any real token.
    /// Whether it is a real, unused, unexpired token is decided by the service, which gives one message for every failure.
    /// </summary>
    public class ValidateResetTokenDTOValidator: AbstractValidator<ValidateResetTokenDTO>
    {
        /// <summary>
        /// Initializes the rules of the reset-token body.
        /// </summary>
        public ValidateResetTokenDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Token).NotEmpty().WithMessage(ParishAcutisMessages.ResetTokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(ParishAcutisMessages.ResetTokenTooLong);
        }
    }
}
