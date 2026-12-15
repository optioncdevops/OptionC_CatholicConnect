namespace CatholicConnect.Parish.Infrastructure.Models.Input.CertificateTemplate
{
    /// <summary>
    /// The editable details of a parish certificate template, shared by the create and the edit on the Report Settings page (both sent as multipart form
    /// data, because they may carry the banner image). The parish and the user are never part of it: the repository takes them from UserContextData.
    /// </summary>
    public class CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the template name (unique among the parish's active templates of the sacrament; CertificateTemplateLimits.NameMaxLength).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the short description, or null (CertificateTemplateLimits.DescriptionMaxLength).</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a new banner image (PNG or JPEG, at most CertificateTemplateLimits.BannerMaxBytes), or null to keep the banner (on a copy: the source's banner).</summary>
        public IFormFile? Banner { get; set; }
    }

    /// <summary>
    /// A new parish certificate template (POST CertificateTemplate/CreateCertificateTemplate, multipart): blank, or an independent copy of a template the parish
    /// sees (built-in, its own, or one of its diocese); a copy also gets its own copy of the source's banner unless a new Banner is sent.
    /// </summary>
    public class CertificateTemplateCreateDTO: CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the sacrament (CertificateSacrament): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony.</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template to copy (a built-in one, one of the parish's own or one of its diocese, of the same sacrament), or null for a blank template.</summary>
        public int? SourceTemplateId { get; set; }
    }

    /// <summary>
    /// The new name, description and banner of a parish certificate template (PUT CertificateTemplate/UpdateCertificateTemplate, multipart); the layout is saved
    /// by the Report API designer.
    /// </summary>
    public class CertificateTemplateUpdateDTO: CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the parish template (Parish.CertificateTemplate.Id); a built-in or diocese template cannot be edited.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the banner is removed (ignored when a new Banner is sent; no error when there is none).</summary>
        public bool RemoveBanner { get; set; }
    }
}
