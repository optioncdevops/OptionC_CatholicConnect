namespace CatholicConnect.Seminary.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for SignInDTO in the Seminary microservice: the e-mail and the password are required and within the column sizes.
    /// </summary>
    public class SignInDTOValidator: AbstractValidator<SignInDTO>
    {
        /// <summary>
        /// Builds the rules of the sign-in form.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse an empty or oversized form with 400 before the action runs.
        /// Validation Details: Email required, an e-mail address, at most AuthenticationLimits.EmailMaxLength characters; Password required, at most
        /// AuthenticationLimits.PasswordMaxLength characters. The password strength is not checked here: an existing password is only compared.
        /// </remarks>
        public SignInDTOValidator()
        {
            RuleFor(input => input.Email).NotEmpty().WithMessage(SeminaryMessages.EmailRequired).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong);
            RuleFor(input => input.Password).NotEmpty().WithMessage(SeminaryMessages.PasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(SeminaryMessages.PasswordTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChooseSeminaryDTO in the Seminary microservice: a seminary must be named.
    /// </summary>
    public class ChooseSeminaryDTOValidator: AbstractValidator<ChooseSeminaryDTO>
    {
        /// <summary>
        /// Builds the rule of the seminary choice.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a choice without a seminary with 400 before the action runs; whether the person is linked to it is checked by the service.
        /// Validation Details: SeminaryId greater than 0.
        /// </remarks>
        public ChooseSeminaryDTOValidator()
        {
            RuleFor(input => input.SeminaryId).GreaterThan(0).WithMessage(SeminaryMessages.SeminaryRequired);
        }
    }
}
