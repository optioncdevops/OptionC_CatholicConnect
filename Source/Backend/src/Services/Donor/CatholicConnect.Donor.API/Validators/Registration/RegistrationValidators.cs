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
            RuleFor(input => input.Email).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SignUpDTO: the rules of CheckEmailDTOValidator, a first and a last name of at most 50 characters and
    /// without digits (AuthenticationLimits.NoDigitsPattern), a password and a required phone number of exactly 10 digits (ProfileLimits.PhonePattern). The strength rule (8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one of !@#$%&amp;) applies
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
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(DonorMessages.FirstNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.FirstNameTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.FirstNameNoDigits);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(DonorMessages.LastNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.LastNameTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.LastNameNoDigits);
            RuleFor(input => input.Password).NotEmpty().WithMessage(DonorMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DonorMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DonorMessages.NewPasswordWeak);
            RuleFor(input => input.PhoneNumber).NotEmpty().WithMessage(DonorMessages.PhoneNumberRequired).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.PhoneNumberInvalid);
        }
    }
}
