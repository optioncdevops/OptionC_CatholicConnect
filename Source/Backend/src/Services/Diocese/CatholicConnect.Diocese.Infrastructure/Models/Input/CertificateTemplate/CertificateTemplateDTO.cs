namespace CatholicConnect.Diocese.Infrastructure.Models.Input.CertificateTemplate
{
    /// <summary>
    /// The fields the create and the edit of a diocese certificate template share (Report Settings dialog): the name, the description and an optional banner image.
    /// </summary>
    public class CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the template name, unique among the diocese's active templates of the sacrament.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null for none.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the banner image (PNG or JPEG, at most 1 MB) the template's tile shows, or null to keep the current one (or, on a copy, the source's).</summary>
        public IFormFile? Banner { get; set; }
    }

    /// <summary>
    /// The New Template and Copy Template input of the diocese Report Settings page (multipart form).
    /// </summary>
    public class CertificateTemplateCreateDTO: CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the sacrament (a CertificateSacrament value).</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template to copy (built-in or one of the diocese's own), or null for a blank template.</summary>
        public int? SourceTemplateId { get; set; }
    }

    /// <summary>
    /// The Edit input of a diocese template on the Report Settings page (multipart form): the details, a new banner or the removal of the current one.
    /// </summary>
    public class CertificateTemplateUpdateDTO: CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the diocese template.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the current banner is removed (ignored when a new banner is sent).</summary>
        public bool RemoveBanner { get; set; }
    }

    /// <summary>
    /// The Set For All Parishes input: the template every parish of the diocese prints its sacrament's certificate with.
    /// </summary>
    public class CertificateTemplateForAllParishesDTO
    {
        /// <summary>Gets or sets the template (built-in or one of the diocese's own); its sacrament is the one that is set.</summary>
        public int TemplateId { get; set; }
    }
}
