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
}
