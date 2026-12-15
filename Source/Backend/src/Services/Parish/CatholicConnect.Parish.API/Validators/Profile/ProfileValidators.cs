namespace CatholicConnect.Parish.API.Validators.Profile
{
    /// <summary>
    /// FluentValidation validator for ContactDTO (the Contact Details dialog): the mobile number (at least 10 digits), the mailing address (line 1, city,
    /// country and zip required; the United States zip format for that country) and, when the physical address differs, the same rules for it. Whether
    /// a country exists and a state belongs to it (and is required) are business rules of the procedure.
    /// </summary>
    public class ContactDTOValidator: AbstractValidator<ContactDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public ContactDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).MaximumLength(ProfileLimits.PhoneMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid);
            RuleFor(input => input.MailingAddressLine1).NotEmpty().WithMessage(ParishMessages.Address1Required).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(ParishMessages.AddressTooLong);
            RuleFor(input => input.MailingAddressLine2).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(ParishMessages.AddressTooLong);
            RuleFor(input => input.MailingCity).NotEmpty().WithMessage(ParishMessages.CityRequired).MaximumLength(ProfileLimits.CityMaxLength).WithMessage(ParishMessages.CityTooLong);
            RuleFor(input => input.MailingStateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => input.MailingStateId is not null);
            RuleFor(input => input.MailingCountryId).GreaterThan(0).WithMessage(ParishMessages.CountryRequired);
            RuleFor(input => input.MailingZipCode).NotEmpty().WithMessage(ParishMessages.ZipRequired).MaximumLength(ProfileLimits.ZipMaxLength).WithMessage(ParishMessages.ZipTooLong);
            RuleFor(input => input.MailingZipCode).Matches(ProfileLimits.UnitedStatesZipPattern).WithMessage(ParishMessages.ZipInvalidUnitedStates).When(input => input.MailingCountryId == ProfileLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.MailingZipCode));
            RuleFor(input => input.PhysicalAddressLine1).NotEmpty().WithMessage(ParishMessages.Address1Required).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(ParishMessages.AddressTooLong).When(input => !input.IsPhysicalSameAsMailing);
            RuleFor(input => input.PhysicalAddressLine2).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(ParishMessages.AddressTooLong).When(input => !input.IsPhysicalSameAsMailing);
            RuleFor(input => input.PhysicalCity).NotEmpty().WithMessage(ParishMessages.CityRequired).MaximumLength(ProfileLimits.CityMaxLength).WithMessage(ParishMessages.CityTooLong).When(input => !input.IsPhysicalSameAsMailing);
            RuleFor(input => input.PhysicalStateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => !input.IsPhysicalSameAsMailing && input.PhysicalStateId is not null);
            RuleFor(input => input.PhysicalCountryId).NotNull().WithMessage(ParishMessages.CountryRequired).GreaterThan(0).WithMessage(ParishMessages.CountryRequired).When(input => !input.IsPhysicalSameAsMailing);
            RuleFor(input => input.PhysicalZipCode).NotEmpty().WithMessage(ParishMessages.ZipRequired).MaximumLength(ProfileLimits.ZipMaxLength).WithMessage(ParishMessages.ZipTooLong).When(input => !input.IsPhysicalSameAsMailing);
            RuleFor(input => input.PhysicalZipCode).Matches(ProfileLimits.UnitedStatesZipPattern).WithMessage(ParishMessages.ZipInvalidUnitedStates).When(input => !input.IsPhysicalSameAsMailing && input.PhysicalCountryId == ProfileLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.PhysicalZipCode));
        }
    }

    /// <summary>
    /// FluentValidation validator for MobileDTO (the Change Number dialog): the same mobile number rules as the Contact Details dialog.
    /// </summary>
    public class MobileDTOValidator: AbstractValidator<MobileDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public MobileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).MaximumLength(ProfileLimits.PhoneMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SendEmailChangeCodeDTO (the Send OTP button of the Change Email dialog): an e-mail address of at most 255 characters.
    /// Whether the e-mail is free is a business rule of the procedure. ChangeEmailDTOValidator includes these rules.
    /// </summary>
    public class SendEmailChangeCodeDTOValidator: AbstractValidator<SendEmailChangeCodeDTO>
    {
        /// <summary>
        /// Declares the rules of the button.
        /// </summary>
        public SendEmailChangeCodeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishMessages.EmailTooLong).EmailAddress().WithMessage(ParishMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChangeEmailDTO (the Save button of the Change Email dialog): the e-mail rules of SendEmailChangeCodeDTOValidator and a code
    /// of exactly six digits. Whether the code is right, live and not exhausted is a business rule of the procedure.
    /// </summary>
    public class ChangeEmailDTOValidator: AbstractValidator<ChangeEmailDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public ChangeEmailDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SendEmailChangeCodeDTOValidator());
            RuleFor(input => input.Code).NotEmpty().WithMessage(ParishMessages.EmailCodeRequired).Matches(ProfileLimits.EmailCodePattern).WithMessage(ParishMessages.EmailCodeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ProfilePhotoDTO (a photo upload): one image, at most 1 MB, a PNG or JPEG by its signature and its extension.
    /// </summary>
    public class ProfilePhotoDTOValidator: AbstractValidator<ProfilePhotoDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ProfilePhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Photo).NotNull().WithMessage(ParishMessages.PhotoRequired).Must(photo => photo is { Length: > 0 }).WithMessage(ParishMessages.PhotoRequired).Must(photo => photo is not null && photo.Length <= ProfileLimits.PhotoMaxBytes).WithMessage(ParishMessages.PhotoTooLarge).Must(photo =>
            {
                if (photo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(photo.FileName);
                Span<byte> header = stackalloc byte[ParishSettingLimits.ImageSignatureLength];
                using var stream = photo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ParishSettingLimits.PngSignature) && string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ParishSettingLimits.JpegSignature) && (string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishMessages.PhotoInvalidType);
        }
    }
}
