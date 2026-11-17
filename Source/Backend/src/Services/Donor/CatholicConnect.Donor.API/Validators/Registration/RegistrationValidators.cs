namespace CatholicConnect.Donor.API.Validators.Registration
{
    /// <summary>
    /// FluentValidation validator for CheckEmailDTO: an organisation id greater than zero and an e-mail address of at most 50 characters.
    /// </summary>
    public class CheckEmailDTOValidator: AbstractValidator<CheckEmailDTO>
    {
        /// <summary>
        /// Declares the rules of the e-mail check of the sign-up form.
        /// </summary>
        public CheckEmailDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).EmailAddress().WithMessage(DonorMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SignUpDTO: the rules of CheckEmailDTOValidator, a first and a last name of at most 50 characters, and a
    /// password. The strength rule (8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one of !@#$%&amp;) applies
    /// to every sign-up password, because the validator cannot tell a new account from an existing one: an existing account whose older
    /// legacy password breaks the rule changes it first (Change Password) before it joins another organisation here.
    /// </summary>
    public class SignUpDTOValidator: AbstractValidator<SignUpDTO>
    {
        /// <summary>
        /// Declares the rules of the sign-up form.
        /// </summary>
        public SignUpDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CheckEmailDTOValidator());
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(DonorMessages.FirstNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(DonorMessages.LastNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.LastNameTooLong);
            RuleFor(input => input.Password).NotEmpty().WithMessage(DonorMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DonorMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DonorMessages.NewPasswordWeak);
        }
    }
}
