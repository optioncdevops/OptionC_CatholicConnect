namespace CatholicConnect.Parish.API.Validators.ParishSetting
{
    /// <summary>
    /// FluentValidation validator for ParishSettingDTO (the General Settings form): with automatic ids every prefix is required, the Family, Member and
    /// Staff prefixes at most 15 characters and the six register prefixes at most 5 (the Parish.ParishSetting columns); with manual ids the prefixes are
    /// ignored. The switches need no rule.
    /// </summary>
    public class ParishSettingDTOValidator: AbstractValidator<ParishSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ParishSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FamilyCodePrefix).NotEmpty().WithMessage(ParishMessages.ProfilePrefixRequired).MaximumLength(ParishSettingLimits.ProfilePrefixMaxLength).WithMessage(ParishMessages.ProfilePrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.MemberCodePrefix).NotEmpty().WithMessage(ParishMessages.ProfilePrefixRequired).MaximumLength(ParishSettingLimits.ProfilePrefixMaxLength).WithMessage(ParishMessages.ProfilePrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.StaffCodePrefix).NotEmpty().WithMessage(ParishMessages.ProfilePrefixRequired).MaximumLength(ParishSettingLimits.ProfilePrefixMaxLength).WithMessage(ParishMessages.ProfilePrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.BaptismCodePrefix).NotEmpty().WithMessage(ParishMessages.RegisterPrefixRequired).MaximumLength(ParishSettingLimits.RegisterPrefixMaxLength).WithMessage(ParishMessages.RegisterPrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.EucharistCodePrefix).NotEmpty().WithMessage(ParishMessages.RegisterPrefixRequired).MaximumLength(ParishSettingLimits.RegisterPrefixMaxLength).WithMessage(ParishMessages.RegisterPrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.ConfirmationCodePrefix).NotEmpty().WithMessage(ParishMessages.RegisterPrefixRequired).MaximumLength(ParishSettingLimits.RegisterPrefixMaxLength).WithMessage(ParishMessages.RegisterPrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.MatrimonyCodePrefix).NotEmpty().WithMessage(ParishMessages.RegisterPrefixRequired).MaximumLength(ParishSettingLimits.RegisterPrefixMaxLength).WithMessage(ParishMessages.RegisterPrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.AnointingCodePrefix).NotEmpty().WithMessage(ParishMessages.RegisterPrefixRequired).MaximumLength(ParishSettingLimits.RegisterPrefixMaxLength).WithMessage(ParishMessages.RegisterPrefixTooLong).When(input => input.IsAutomaticCode);
            RuleFor(input => input.BereavementCodePrefix).NotEmpty().WithMessage(ParishMessages.RegisterPrefixRequired).MaximumLength(ParishSettingLimits.RegisterPrefixMaxLength).WithMessage(ParishMessages.RegisterPrefixTooLong).When(input => input.IsAutomaticCode);
        }
    }

    /// <summary>
    /// FluentValidation validator for BannerDTO (a banner upload): one image, at most 2 MB, a PNG or JPEG by its signature and its extension.
    /// </summary>
    public class BannerDTOValidator: AbstractValidator<BannerDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public BannerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Image).NotNull().WithMessage(ParishMessages.BannerRequired).Must(image => image is { Length: > 0 }).WithMessage(ParishMessages.BannerRequired).Must(image => image is not null && image.Length <= ParishSettingLimits.BannerMaxBytes).WithMessage(ParishMessages.BannerTooLarge).Must(image =>
            {
                if (image is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(image.FileName);
                Span<byte> header = stackalloc byte[ParishSettingLimits.ImageSignatureLength];
                using var stream = image.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ParishSettingLimits.PngSignature) && string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ParishSettingLimits.JpegSignature) && (string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishMessages.BannerInvalidType);
        }
    }
}
