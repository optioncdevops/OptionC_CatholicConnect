namespace CatholicConnect.Parish.API.Validators.CertificateTemplate
{
    /// <summary>
    /// FluentValidation validator for CertificateSacramentDTO, the base of every certificate template input: the sacrament is one of the four.
    /// </summary>
    public class CertificateSacramentDTOValidator: AbstractValidator<CertificateSacramentDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateSacramentDTOValidator"/> class with the sacrament rule.
        /// </summary>
        public CertificateSacramentDTOValidator()
        {
            RuleFor(input => input.SacramentType).Must(value => Enum.IsDefined((CertificateSacrament)value)).WithMessage(ParishMessages.CertificateSacramentInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateDTO (Report Settings save): the sacrament is one of the four and a template is chosen.
    /// Whether the template belongs to the sacrament is checked by the procedure (it needs data).
    /// </summary>
    public class CertificateTemplateDTOValidator: AbstractValidator<CertificateTemplateDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateDTOValidator"/> class with the rules of the save.
        /// </summary>
        public CertificateTemplateDTOValidator()
        {
            Include(new CertificateSacramentDTOValidator());
            RuleFor(input => input.TemplateId).GreaterThan(0).WithMessage(ParishMessages.CertificateTemplateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomCertificateTemplateDTO (the Add Template page of Report Settings): the sacrament is one of the four, the name is
    /// required and at most 100 characters, the description at most 300, and the preview image is required, at most 2 MB, a PNG or JPEG by its signature
    /// and its extension. Whether the name is already used by the parish is checked by the procedure (it needs data).
    /// </summary>
    public class CustomCertificateTemplateDTOValidator: AbstractValidator<CustomCertificateTemplateDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CustomCertificateTemplateDTOValidator"/> class with the rules of the add.
        /// </summary>
        public CustomCertificateTemplateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CertificateSacramentDTOValidator());
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.CertificateTemplateNameRequired).MaximumLength(CertificateTemplateLimits.NameMaxLength).WithMessage(ParishMessages.CertificateTemplateNameTooLong);
            RuleFor(input => input.Description).MaximumLength(CertificateTemplateLimits.DescriptionMaxLength).WithMessage(ParishMessages.CertificateTemplateDescriptionTooLong);
            RuleFor(input => input.Image).NotNull().WithMessage(ParishMessages.CertificateTemplateImageRequired).Must(image => image is { Length: > 0 }).WithMessage(ParishMessages.CertificateTemplateImageRequired).Must(image => image is not null && image.Length <= CertificateTemplateLimits.ImageMaxBytes).WithMessage(ParishMessages.CertificateTemplateImageTooLarge).Must(image =>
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
            }).WithMessage(ParishMessages.CertificateTemplateImageInvalidType);
        }
    }
}
