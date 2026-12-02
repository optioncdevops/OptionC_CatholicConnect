namespace CatholicConnect.Parish.Infrastructure.Models.Input.CertificateTemplate
{
    /// <summary>
    /// The editable details of a parish certificate template, shared by the create and the rename on the Report Settings page. The parish and the user
    /// are never part of it: the repository takes them from UserContextData.
    /// </summary>
    public class CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the template name (unique among the parish's active templates of the sacrament; CertificateTemplateLimits.NameMaxLength).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the short description, or null (CertificateTemplateLimits.DescriptionMaxLength).</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// A new parish certificate template (POST CertificateTemplate/CreateCertificateTemplate): blank, or an independent copy of a template the parish sees.
    /// </summary>
    public class CertificateTemplateCreateDTO: CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the sacrament (CertificateSacrament): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony.</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template to copy (a built-in one or one of the parish's own, of the same sacrament), or null for a blank template.</summary>
        public int? SourceTemplateId { get; set; }
    }

    /// <summary>
    /// The new name and description of a parish certificate template (PUT CertificateTemplate/UpdateCertificateTemplate); the layout is saved by the Report API designer.
    /// </summary>
    public class CertificateTemplateUpdateDTO: CertificateTemplateDetailsBaseDTO
    {
        /// <summary>Gets or sets the parish template (Parish.CertificateTemplate.Id); a built-in template cannot be renamed.</summary>
        public int Id { get; set; }
    }
}
