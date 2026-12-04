namespace CatholicConnect.Event.API.Validators.Participant
{
    /// <summary>
    /// FluentValidation validator for ParticipantSignUpDTO in the Event microservice: the legacy sign-up rules (required names, address, phone; e-mail form; the
    /// password rules of the staff accounts) with the sizes of Event.Participant (ParticipantLimits). The e-mail duplicate rule is the procedure's (Conflict).
    /// </summary>
    public class ParticipantSignUpDTOValidator: AbstractValidator<ParticipantSignUpDTO>
    {
        /// <summary>
        /// Builds the rules of the sign-up form.
        /// </summary>
        public ParticipantSignUpDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.ParticipantEmailRequired).Must(email => email.Trim().Length <= AuthenticationLimits.EmailMaxLength).WithMessage(EventMessages.ParticipantEmailInvalid).Matches(InvitationLimits.EmailPattern).WithMessage(EventMessages.ParticipantEmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(EventMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(EventMessages.ParticipantPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(EventMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(EventMessages.ParticipantPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(EventMessages.ParticipantPasswordsDoNotMatch);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(EventMessages.ParticipantFirstNameRequired).Must(name => name.Trim().Length <= ParticipantLimits.NameMaxLength).WithMessage(EventMessages.ParticipantFirstNameTooLong);
            RuleFor(input => input.MiddleName).Must(name => name is null || name.Trim().Length <= ParticipantLimits.NameMaxLength).WithMessage(EventMessages.ParticipantMiddleNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(EventMessages.ParticipantLastNameRequired).Must(name => name.Trim().Length <= ParticipantLimits.NameMaxLength).WithMessage(EventMessages.ParticipantLastNameTooLong);
            RuleFor(input => input.FirstName).Matches(ParticipantLimits.NamePattern).WithMessage(EventMessages.ParticipantNameInvalid).When(input => !string.IsNullOrWhiteSpace(input.FirstName));
            RuleFor(input => input.MiddleName).Matches(ParticipantLimits.NamePattern).WithMessage(EventMessages.ParticipantNameInvalid).When(input => !string.IsNullOrWhiteSpace(input.MiddleName));
            RuleFor(input => input.LastName).Matches(ParticipantLimits.NamePattern).WithMessage(EventMessages.ParticipantNameInvalid).When(input => !string.IsNullOrWhiteSpace(input.LastName));
            RuleFor(input => input.DateOfBirth).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) < DateOnly.FromDateTime(DateTime.UtcNow)).WithMessage(EventMessages.ParticipantDateOfBirthInvalid).When(input => !string.IsNullOrWhiteSpace(input.DateOfBirth));
            RuleFor(input => input.Gender).InclusiveBetween(ParticipantLimits.GenderMin, ParticipantLimits.GenderMax).WithMessage(EventMessages.ParticipantGenderInvalid).When(input => input.Gender is not null);
            RuleFor(input => input.Phone).Must(phone => phone!.Trim().Length <= ParticipantLimits.PhoneMaxLength).WithMessage(EventMessages.ParticipantPhoneTooLong).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.AddressLine1).Must(line => line!.Trim().Length <= ParticipantLimits.AddressMaxLength).WithMessage(EventMessages.ParticipantAddressTooLong).When(input => !string.IsNullOrWhiteSpace(input.AddressLine1));
            RuleFor(input => input.AddressLine2).Must(line => line is null || line.Trim().Length <= ParticipantLimits.AddressMaxLength).WithMessage(EventMessages.ParticipantAddressTooLong);
            RuleFor(input => input.City).Must(city => city!.Trim().Length <= ParticipantLimits.CityMaxLength).WithMessage(EventMessages.ParticipantCityTooLong).When(input => !string.IsNullOrWhiteSpace(input.City));
            RuleFor(input => input.ZipCode).Must(zip => zip!.Trim().Length <= ParticipantLimits.ZipCodeMaxLength).WithMessage(EventMessages.ParticipantZipCodeTooLong).When(input => !string.IsNullOrWhiteSpace(input.ZipCode));
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(EventMessages.ParticipantPlaceInvalid).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(EventMessages.ParticipantPlaceInvalid).When(input => input.CountryId is not null);
            RuleFor(input => input.CaptchaId).NotEmpty().WithMessage(EventMessages.CaptchaFailed).MaximumLength(ParticipantLimits.CaptchaIdLength).WithMessage(EventMessages.CaptchaFailed);
            RuleFor(input => input.CaptchaAnswer).NotEmpty().WithMessage(EventMessages.CaptchaFailed).MaximumLength(ParticipantLimits.CaptchaAnswerMaxLength).WithMessage(EventMessages.CaptchaFailed);
        }
    }

    /// <summary>
    /// FluentValidation validator for VerifyEmailDTO in the Event microservice: the code is six digits.
    /// </summary>
    public class VerifyEmailDTOValidator: AbstractValidator<VerifyEmailDTO>
    {
        /// <summary>
        /// Builds the rule of the verification code.
        /// </summary>
        public VerifyEmailDTOValidator()
        {
            RuleFor(input => input.Code).Matches(ParticipantLimits.CodePattern).WithMessage(EventMessages.VerificationCodeInvalid);
        }
    }
}
