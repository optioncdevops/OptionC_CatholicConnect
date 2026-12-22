namespace CatholicConnect.Diocese.API.Validators.CertificateTemplate
{
    /// <summary>
    /// FluentValidation validator for CertificateTemplateDetailsBaseDTO, the rules shared by the create and the edit of a diocese template: a name of at most
    /// CertificateTemplateLimits.NameMaxLength characters, a description of at most CertificateTemplateLimits.DescriptionMaxLength, and a banner that, when
    /// sent, is not empty (zero bytes answers "The Banner Image Is Empty."), is at most 1 MB and is a PNG or JPEG by its signature and its extension.
    /// </summary>
    public class CertificateTemplateDetailsBaseDTOValidator: AbstractValidator<CertificateTemplateDetailsBaseDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateDetailsBaseDTOValidator"/> class with the shared rules.
        /// </summary>
        public CertificateTemplateDetailsBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.CertificateTemplateNameRequired).MaximumLength(CertificateTemplateLimits.NameMaxLength).WithMessage(DioceseMessages.CertificateTemplateNameTooLong).Must(value => !ConversionHelper.HasMarkup(value)).WithMessage(DioceseMessages.CertificateTemplateNameHasMarkup);
            RuleFor(input => input.Description).MaximumLength(CertificateTemplateLimits.DescriptionMaxLength).WithMessage(DioceseMessages.CertificateTemplateDescriptionTooLong);
            RuleFor(input => input.Banner).Must(banner => banner is { Length: > 0 }).WithMessage(DioceseMessages.CertificateBannerRequired).Must(banner => banner is not null && banner.Length <= CertificateTemplateLimits.BannerMaxBytes).WithMessage(DioceseMessages.CertificateBannerTooLarge).Must(banner =>
            {
                if (banner is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(banner.FileName);
                Span<byte> header = stackalloc byte[DioceseSettingLimits.ImageSignatureLength];
                using var stream = banner.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(DioceseSettingLimits.PngSignature) && string.Equals(extension, DioceseSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(DioceseSettingLimits.JpegSignature) && (string.Equals(extension, DioceseSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, DioceseSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(DioceseMessages.CertificateBannerInvalidType).When(input => input.Banner is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateCreateDTO (Report Settings, New Template and Copy Template): the shared rules, the sacrament is given (0
    /// answers "Sacrament Is Required.") and is one of the four, and a template to copy, when given, is a positive identifier. Whether the source is available to the diocese and the name is free is checked by the procedure.
    /// </summary>
    public class CertificateTemplateCreateDTOValidator: AbstractValidator<CertificateTemplateCreateDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateCreateDTOValidator"/> class with the rules of the create.
        /// </summary>
        public CertificateTemplateCreateDTOValidator()
        {
            Include(new CertificateTemplateDetailsBaseDTOValidator());
            RuleFor(input => input.SacramentType).Cascade(CascadeMode.Stop).NotEqual(0).WithMessage(ReportSettingMessages.CertificateSacramentRequired).Must(value => Enum.IsDefined((CertificateSacrament)value)).WithMessage(DioceseMessages.CertificateSacramentInvalid);
            RuleFor(input => input.SourceTemplateId).GreaterThan(0).When(input => input.SourceTemplateId.HasValue).WithMessage(DioceseMessages.CertificateTemplateSourceRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateUpdateDTO (Report Settings, Edit of a diocese template): the shared rules and a template identifier.
    /// Whether the template is one of the diocese's own and the name is free is checked by the procedure.
    /// </summary>
    public class CertificateTemplateUpdateDTOValidator: AbstractValidator<CertificateTemplateUpdateDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateUpdateDTOValidator"/> class with the rules of the edit.
        /// </summary>
        public CertificateTemplateUpdateDTOValidator()
        {
            Include(new CertificateTemplateDetailsBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.CertificateTemplateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CertificateTemplateForAllParishesDTO (Report Settings, Set For All Parishes): a template is chosen. Whether it is a built-in
    /// template or one of the diocese's own is checked by the procedure.
    /// </summary>
    public class CertificateTemplateForAllParishesDTOValidator: AbstractValidator<CertificateTemplateForAllParishesDTO>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateTemplateForAllParishesDTOValidator"/> class with the rule of the setting.
        /// </summary>
        public CertificateTemplateForAllParishesDTOValidator()
        {
            RuleFor(input => input.TemplateId).GreaterThan(0).WithMessage(DioceseMessages.CertificateTemplateRequired);
        }
    }
}
