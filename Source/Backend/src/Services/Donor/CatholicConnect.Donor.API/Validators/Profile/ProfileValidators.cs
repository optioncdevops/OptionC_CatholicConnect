namespace CatholicConnect.Donor.API.Validators.Profile
{
    /// <summary>
    /// FluentValidation validator for ProfileDTO, the donor profile of My Profile and the base of Add Donor and the Admin's donor edit:
    /// first and last name required (50, no digits: AuthenticationLimits.NoDigitsPattern), phone number required (10 digits), home and work numbers 10 digits when given, date of birth in the
    /// past, gender 1 to 3 or none, address lines 100, cities 50 and without digits when given, zip codes 5 digits or zip+4, state and country ids greater than zero when
    /// given (the procedure checks them against the look-up lists), and the five free texts at the legacy form limits (200, 200, 100, 200, 200).
    /// </summary>
    public class ProfileDTOValidator: AbstractValidator<ProfileDTO>
    {
        /// <summary>
        /// Declares the rules of the profile.
        /// </summary>
        public ProfileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(DonorMessages.FirstNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.FirstNameTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.FirstNameNoDigits);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(DonorMessages.LastNameRequired).MaximumLength(AuthenticationLimits.NameMaxLength).WithMessage(DonorMessages.LastNameTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.LastNameNoDigits);
            RuleFor(input => input.Gender).InclusiveBetween(ProfileLimits.GenderMin, ProfileLimits.GenderMax).WithMessage(DonorMessages.GenderInvalid).When(input => input.Gender.HasValue);
            RuleFor(input => input.PhoneNumber).NotEmpty().WithMessage(DonorMessages.PhoneNumberRequired).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.PhoneNumberInvalid);
            RuleFor(input => input.HomeNumber).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.HomeNumberInvalid).When(input => !string.IsNullOrEmpty(input.HomeNumber));
            RuleFor(input => input.WorkNumber).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.WorkNumberInvalid).When(input => !string.IsNullOrEmpty(input.WorkNumber));
            RuleFor(input => input.DateOfBirth).LessThan(_ => DateTime.Today).WithMessage(DonorMessages.DateOfBirthInFuture).When(input => input.DateOfBirth.HasValue);
            RuleFor(input => input.PhysicalAddress1).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DonorMessages.AddressTooLong);
            RuleFor(input => input.PhysicalAddress2).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DonorMessages.AddressTooLong);
            RuleFor(input => input.PhysicalCity).MaximumLength(ProfileLimits.CityMaxLength).WithMessage(DonorMessages.CityTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.CityNoDigits).When(input => !string.IsNullOrEmpty(input.PhysicalCity), ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.PhysicalState).GreaterThan(0).WithMessage(DonorMessages.StateInvalid).When(input => input.PhysicalState.HasValue);
            RuleFor(input => input.PhysicalZipCode).Matches(ProfileLimits.ZipCodePattern).WithMessage(DonorMessages.ZipCodeInvalid).When(input => !string.IsNullOrEmpty(input.PhysicalZipCode));
            RuleFor(input => input.PhysicalCountry).GreaterThan(0).WithMessage(DonorMessages.CountryInvalid).When(input => input.PhysicalCountry.HasValue);
            RuleFor(input => input.MailingAddress1).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DonorMessages.AddressTooLong);
            RuleFor(input => input.MailingAddress2).MaximumLength(ProfileLimits.AddressMaxLength).WithMessage(DonorMessages.AddressTooLong);
            RuleFor(input => input.MailingCity).MaximumLength(ProfileLimits.CityMaxLength).WithMessage(DonorMessages.CityTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.CityNoDigits).When(input => !string.IsNullOrEmpty(input.MailingCity), ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.MailingState).GreaterThan(0).WithMessage(DonorMessages.StateInvalid).When(input => input.MailingState.HasValue);
            RuleFor(input => input.MailingZipCode).Matches(ProfileLimits.ZipCodePattern).WithMessage(DonorMessages.ZipCodeInvalid).When(input => !string.IsNullOrEmpty(input.MailingZipCode));
            RuleFor(input => input.MailingCountry).GreaterThan(0).WithMessage(DonorMessages.CountryInvalid).When(input => input.MailingCountry.HasValue);
            RuleFor(input => input.EducationLevel).MaximumLength(ProfileLimits.EducationLevelMaxLength).WithMessage(DonorMessages.EducationLevelTooLong);
            RuleFor(input => input.CollegeAttended).MaximumLength(ProfileLimits.CollegeAttendedMaxLength).WithMessage(DonorMessages.CollegeAttendedTooLong);
            RuleFor(input => input.HighSchoolAttended).MaximumLength(ProfileLimits.HighSchoolAttendedMaxLength).WithMessage(DonorMessages.HighSchoolAttendedTooLong);
            RuleFor(input => input.Occupation).MaximumLength(ProfileLimits.OccupationMaxLength).WithMessage(DonorMessages.OccupationTooLong);
            RuleFor(input => input.Interests).MaximumLength(ProfileLimits.InterestsMaxLength).WithMessage(DonorMessages.InterestsTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ImageUploadDTO and the base of the photo and logo uploads (PHASE.md 2.2 D-A.39): a file is required, at
    /// most 1 MB, with the extension .png, .jpg, .jpeg or .gif, and its first bytes must be the signature of that type (a renamed file is refused).
    /// </summary>
    public class ImageUploadDTOValidator: AbstractValidator<ImageUploadDTO>
    {
        /// <summary>
        /// Declares the rules of an image upload.
        /// </summary>
        public ImageUploadDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(DonorMessages.ImageRequired).Must(file => file is { Length: > 0 }).WithMessage(DonorMessages.ImageRequired).Must(file => file is not null && file.Length <= ImageUploadLimits.MaxBytes).WithMessage(DonorMessages.ImageTooLarge).Must(file =>
            {
                if (file is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[ImageUploadLimits.SignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ImageUploadLimits.PngSignature) && string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ImageUploadLimits.JpegSignature) && (string.Equals(extension, ImageUploadLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ImageUploadLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                bool isGif = bytes.StartsWith(ImageUploadLimits.GifSignature) && string.Equals(extension, ImageUploadLimits.GifExtension, StringComparison.OrdinalIgnoreCase);
                return isPng || isJpeg || isGif;
            }).WithMessage(DonorMessages.ImageInvalidType);
        }
    }
}
