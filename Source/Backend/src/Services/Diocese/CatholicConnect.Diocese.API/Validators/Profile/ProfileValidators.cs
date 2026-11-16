namespace CatholicConnect.Diocese.API.Validators.Profile
{
    /// <summary>
    /// FluentValidation validator for ContactDTO (the Contact Details dialog of My Profile): the mobile number (the format of the Pastors and Staff forms), the address (line 1, city, zip
    /// code, country required; lengths equal the Diocese.Person columns) and, only when the mailing address differs, the same rules for it. Whether a state is required and whether it
    /// belongs to the country are business rules of the procedure.
    /// </summary>
    public class ContactDTOValidator: AbstractValidator<ContactDTO>
    {
        /// <summary>
        /// Declares the rules of the contact details.
        /// </summary>
        public ContactDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).MaximumLength(ProfileLimits.MobileMaxLength).WithMessage(DioceseMessages.MobileInvalid).Matches(VicariateLimits.MobilePattern).WithMessage(DioceseMessages.MobileInvalid);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DioceseMessages.AddressLine1Required).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(DioceseMessages.CityRequired).MaximumLength(ProfileLimits.CityMaxLength).WithMessage(DioceseMessages.CityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DioceseMessages.StateRequired).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DioceseMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DioceseMessages.ZipCodeRequired).MaximumLength(ProfileLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid);
            When(input => !input.MailingSameAsAddress, () =>
            {
                RuleFor(input => input.MailingAddressLine1).NotEmpty().WithMessage(DioceseMessages.ProfileMailingAddressLine1Required).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong);
                RuleFor(input => input.MailingAddressLine2).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong);
                RuleFor(input => input.MailingCity).NotEmpty().WithMessage(DioceseMessages.ProfileMailingCityRequired).MaximumLength(ProfileLimits.CityMaxLength).WithMessage(DioceseMessages.CityTooLong);
                RuleFor(input => input.MailingStateId).GreaterThan(0).WithMessage(DioceseMessages.ProfileMailingStateRequired).When(input => input.MailingStateId is not null);
                RuleFor(input => input.MailingCountryId).NotNull().WithMessage(DioceseMessages.ProfileMailingCountryRequired).GreaterThan(0).WithMessage(DioceseMessages.ProfileMailingCountryRequired);
                RuleFor(input => input.MailingZipCode).NotEmpty().WithMessage(DioceseMessages.ProfileMailingZipCodeRequired).MaximumLength(ProfileLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for ProfilePhotoDTO (a photo upload): the image rules shared by every image upload of the Diocese service (present, PNG or JPEG by its signature and
    /// extension) plus at most ProfileLimits.PhotoMaxBytes (1 MB).
    /// </summary>
    public class ProfilePhotoDTOValidator: AbstractValidator<ProfilePhotoDTO>
    {
        /// <summary>
        /// Declares the rules of the photo upload.
        /// </summary>
        public ProfilePhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= ProfileLimits.PhotoMaxBytes).WithMessage(DioceseMessages.ProfilePhotoTooLarge);
        }
    }
}
