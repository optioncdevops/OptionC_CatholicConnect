namespace CatholicConnect.Parish.API.Validators.CertificateTemplate
{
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
            RuleFor(input => input.SacramentType).Must(value => Enum.IsDefined((CertificateSacrament)value)).WithMessage(ParishMessages.CertificateSacramentInvalid);
            RuleFor(input => input.TemplateId).GreaterThan(0).WithMessage(ParishMessages.CertificateTemplateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateDetailsBaseDTO, the rules shared by the create and the rename of a parish template: a name of at most
    /// CertificateTemplateLimits.NameMaxLength characters and a description of at most CertificateTemplateLimits.DescriptionMaxLength.
    /// </summary>
    public class CertificateTemplateDetailsBaseDTOValidator: AbstractValidator<CertificateTemplateDetailsBaseDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateDetailsBaseDTOValidator"/> class with the shared rules.
        /// </summary>
        public CertificateTemplateDetailsBaseDTOValidator()
        {
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.CertificateTemplateNameRequired).MaximumLength(CertificateTemplateLimits.NameMaxLength).WithMessage(ParishMessages.CertificateTemplateNameTooLong);
            RuleFor(input => input.Description).MaximumLength(CertificateTemplateLimits.DescriptionMaxLength).WithMessage(ParishMessages.CertificateTemplateDescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateCreateDTO (Report Settings, New Template and Copy Template): the shared rules, the sacrament is one of
    /// the four and a template to copy, when given, is a positive identifier. Whether the source is available to the parish and the name is free is checked by the procedure.
    /// </summary>
    public class CertificateTemplateCreateDTOValidator: AbstractValidator<CertificateTemplateCreateDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateCreateDTOValidator"/> class with the rules of the create.
        /// </summary>
        public CertificateTemplateCreateDTOValidator()
        {
            Include(new CertificateTemplateDetailsBaseDTOValidator());
            RuleFor(input => input.SacramentType).Must(value => Enum.IsDefined((CertificateSacrament)value)).WithMessage(ParishMessages.CertificateSacramentInvalid);
            RuleFor(input => input.SourceTemplateId).GreaterThan(0).When(input => input.SourceTemplateId.HasValue).WithMessage(ParishMessages.CertificateTemplateSourceRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateUpdateDTO (Report Settings, Edit of a parish template): the shared rules and a template identifier.
    /// Whether the template is one of the parish's own and the name is free is checked by the procedure.
    /// </summary>
    public class CertificateTemplateUpdateDTOValidator: AbstractValidator<CertificateTemplateUpdateDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateUpdateDTOValidator"/> class with the rules of the rename.
        /// </summary>
        public CertificateTemplateUpdateDTOValidator()
        {
            Include(new CertificateTemplateDetailsBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CertificateTemplateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateBannerDTO (Report Settings, the banner of a parish template): a template identifier and one image, at
    /// most 1 MB, a PNG or JPEG by its signature and its extension. Whether the template is one of the parish's own is checked by the procedure.
    /// </summary>
    public class CertificateTemplateBannerDTOValidator: AbstractValidator<CertificateTemplateBannerDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateBannerDTOValidator"/> class with the rules of the upload.
        /// </summary>
        public CertificateTemplateBannerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CertificateTemplateRequired);
            RuleFor(input => input.Banner).NotNull().WithMessage(ParishMessages.CertificateBannerRequired).Must(banner => banner is { Length: > 0 }).WithMessage(ParishMessages.CertificateBannerRequired).Must(banner => banner is not null && banner.Length <= CertificateTemplateLimits.BannerMaxBytes).WithMessage(ParishMessages.CertificateBannerTooLarge).Must(banner =>
            {
                if (banner is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(banner.FileName);
                Span<byte> header = stackalloc byte[ParishSettingLimits.ImageSignatureLength];
                using var stream = banner.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ParishSettingLimits.PngSignature) && string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ParishSettingLimits.JpegSignature) && (string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishMessages.CertificateBannerInvalidType);
        }
    }
}
