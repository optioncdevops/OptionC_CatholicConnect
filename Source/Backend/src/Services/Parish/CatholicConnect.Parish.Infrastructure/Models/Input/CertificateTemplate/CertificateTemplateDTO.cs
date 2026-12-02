namespace CatholicConnect.Parish.Infrastructure.Models.Input.CertificateTemplate
{
    /// <summary>
    /// The sacrament every certificate template input names: the base of the template choice and of a custom template.
    /// The parish and the user are never part of an input: the repository takes them from UserContextData.
    /// </summary>
    public class CertificateSacramentDTO
    {
        /// <summary>Gets or sets the sacrament (CertificateSacrament): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony.</summary>
        public int SacramentType { get; set; }
    }

    /// <summary>
    /// The certificate template a parish chooses for one sacrament on the Report Settings page (PUT CertificateTemplate/SaveCertificateTemplate).
    /// </summary>
    public class CertificateTemplateDTO: CertificateSacramentDTO
    {
        /// <summary>Gets or sets the chosen template (Parish.CertificateTemplate.Id); the procedure accepts only an active template of SacramentType the parish may use.</summary>
        public int TemplateId { get; set; }
    }

    /// <summary>
    /// A custom certificate template of the parish (POST CertificateTemplate/SaveCustomCertificateTemplate, multipart): its name, description and
    /// preview image (required, PNG or JPEG, at most 2 MB).
    /// </summary>
    public class CustomCertificateTemplateDTO: CertificateSacramentDTO
    {
        /// <summary>Gets or sets the template name (required, at most 100 characters, unique per parish and sacrament).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the short description of the layout (at most 300 characters), or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the preview image shown on the template tile.</summary>
        public IFormFile? Image { get; set; }
    }
}
