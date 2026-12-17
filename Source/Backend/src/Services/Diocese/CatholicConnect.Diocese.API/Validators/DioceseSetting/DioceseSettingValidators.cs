namespace CatholicConnect.Diocese.API.Validators.DioceseSetting
{
    /// <summary>
    /// FluentValidation validator for DioceseSettingDTO (the General Settings form): with automatic ids every prefix is required, holds only letters, digits and
    /// hyphens and is at most 15 characters (the Diocese.DioceseSetting columns); with typed ids the prefixes are ignored. The Google Calendar fields are optional
    /// and limited to their column sizes; a Google Calendar id has no space and a Google Calendar url is an absolute https address.
    /// </summary>
    public class DioceseSettingDTOValidator: AbstractValidator<DioceseSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public DioceseSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.VicariatePrefix).NotEmpty().WithMessage(AdministrationMessages.VicariatePrefixRequired).Must(prefix => prefix!.All(character => char.IsAsciiLetterOrDigit(character) || character == DioceseSettingLimits.PrefixSeparator)).WithMessage(AdministrationMessages.VicariatePrefixInvalid).MaximumLength(DioceseSettingLimits.PrefixMaxLength).WithMessage(DioceseMessages.SettingPrefixTooLong).When(input => input.IsAutoCode);
            RuleFor(input => input.ParishPrefix).NotEmpty().WithMessage(AdministrationMessages.ParishPrefixRequired).Must(prefix => prefix!.All(character => char.IsAsciiLetterOrDigit(character) || character == DioceseSettingLimits.PrefixSeparator)).WithMessage(AdministrationMessages.ParishPrefixInvalid).MaximumLength(DioceseSettingLimits.PrefixMaxLength).WithMessage(DioceseMessages.SettingPrefixTooLong).When(input => input.IsAutoCode);
            RuleFor(input => input.MissionParishPrefix).NotEmpty().WithMessage(AdministrationMessages.MissionParishPrefixRequired).Must(prefix => prefix!.All(character => char.IsAsciiLetterOrDigit(character) || character == DioceseSettingLimits.PrefixSeparator)).WithMessage(AdministrationMessages.MissionParishPrefixInvalid).MaximumLength(DioceseSettingLimits.PrefixMaxLength).WithMessage(DioceseMessages.SettingPrefixTooLong).When(input => input.IsAutoCode);
            RuleFor(input => input.StaffPrefix).NotEmpty().WithMessage(AdministrationMessages.StaffPrefixRequired).Must(prefix => prefix!.All(character => char.IsAsciiLetterOrDigit(character) || character == DioceseSettingLimits.PrefixSeparator)).WithMessage(AdministrationMessages.StaffPrefixInvalid).MaximumLength(DioceseSettingLimits.PrefixMaxLength).WithMessage(DioceseMessages.SettingPrefixTooLong).When(input => input.IsAutoCode);
            RuleFor(input => input.GoogleCalendarId).MaximumLength(DioceseSettingLimits.GoogleCalendarIdMaxLength).WithMessage(DioceseMessages.GoogleCalendarIdTooLong).Must(id => !id!.Any(char.IsWhiteSpace)).WithMessage(AdministrationMessages.GoogleCalendarIdInvalid).When(input => !string.IsNullOrEmpty(input.GoogleCalendarId));
            RuleFor(input => input.GoogleCalendarUrl).MaximumLength(DioceseSettingLimits.GoogleCalendarUrlMaxLength).WithMessage(DioceseMessages.GoogleCalendarUrlTooLong).Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps).WithMessage(AdministrationMessages.GoogleCalendarUrlInvalid).When(input => !string.IsNullOrEmpty(input.GoogleCalendarUrl));
        }
    }

    /// <summary>
    /// FluentValidation base validator of the image uploads (DioceseImageDTO): an image is present and is a PNG or JPEG by its signature and its extension. The
    /// banner, logo and signature validators include it and add their own size limit.
    /// </summary>
    public class DioceseImageDTOValidator: AbstractValidator<DioceseImageDTO>
    {
        /// <summary>
        /// Declares the rules every image upload shares.
        /// </summary>
        public DioceseImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Image).NotNull().WithMessage(DioceseMessages.ImageRequired).Must(image => image is { Length: > 0 }).WithMessage(DioceseMessages.ImageRequired).Must(image =>
            {
                if (image is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(image.FileName);
                Span<byte> header = stackalloc byte[DioceseSettingLimits.ImageSignatureLength];
                using var stream = image.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(DioceseSettingLimits.PngSignature) && string.Equals(extension, DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(DioceseSettingLimits.JpegSignature) && (string.Equals(extension, DioceseSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, DioceseSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(DioceseMessages.ImageInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseBannerDTO (a banner upload): the image rules plus at most 2 MB.
    /// </summary>
    public class DioceseBannerDTOValidator: AbstractValidator<DioceseBannerDTO>
    {
        /// <summary>
        /// Declares the rules of the banner upload.
        /// </summary>
        public DioceseBannerDTOValidator()
        {
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= DioceseSettingLimits.BannerMaxBytes).WithMessage(DioceseMessages.BannerTooLarge);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseLogoDTO (the logo upload): the image rules plus at most 1 MB.
    /// </summary>
    public class DioceseLogoDTOValidator: AbstractValidator<DioceseLogoDTO>
    {
        /// <summary>
        /// Declares the rules of the logo upload.
        /// </summary>
        public DioceseLogoDTOValidator()
        {
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= DioceseSettingLimits.LogoMaxBytes).WithMessage(DioceseMessages.LogoTooLarge);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseSignatureDTO (the digital signature upload): the image rules plus at most 1 MB.
    /// </summary>
    public class DioceseSignatureDTOValidator: AbstractValidator<DioceseSignatureDTO>
    {
        /// <summary>
        /// Declares the rules of the signature upload.
        /// </summary>
        public DioceseSignatureDTOValidator()
        {
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= DioceseSettingLimits.LogoMaxBytes).WithMessage(DioceseMessages.LogoTooLarge);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseTimeZoneDTO: the zone must be one of the seven supported USA time zones (IANA ids).
    /// </summary>
    public class DioceseTimeZoneDTOValidator: AbstractValidator<DioceseTimeZoneDTO>
    {
        /// <summary>
        /// Declares the rule of the time zone.
        /// </summary>
        public DioceseTimeZoneDTOValidator()
        {
            RuleFor(input => input.TimeZoneId).Must(UsaTimeZones.IsSupported).WithMessage(DioceseMessages.DioceseTimeZoneInvalid);
        }
    }
}