namespace CatholicConnect.Parish.Infrastructure.Models.Output.CertificateTemplate
{
    /// <summary>
    /// The template code a parish prints one sacrament's certificate with (Parish.usp_CertificateTemplate_Manage ActionId 3); the base of the list row.
    /// </summary>
    public class SelectedCertificateTemplateResult
    {
        /// <summary>Gets or sets the sacrament (CertificateSacrament).</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template code, the value of the Report API's "template" URL parameter (for example "Standard").</summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// One certificate template of the Report Settings list (Parish.usp_CertificateTemplate_Manage ActionId 1).
    /// </summary>
    public class CertificateTemplateResult: SelectedCertificateTemplateResult
    {
        /// <summary>Gets or sets the template identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name shown on the page.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the short description of the layout, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether a parish without a choice prints this template.</summary>
        public bool IsDefault { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish prints this template (its choice, else the default).</summary>
        public bool IsSelected { get; set; }
    }

    /// <summary>
    /// The outcome of a save (Parish.usp_CertificateTemplate_Manage ActionId 2), read as CertificateTemplateSaveStatus.
    /// </summary>
    public class CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the outcome: 1 done, 0 the parish does not exist, -1 the template is not an active template of the sacrament.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcomes of Parish.usp_CertificateTemplate_Manage ActionId 2.
    /// </summary>
    public enum CertificateTemplateSaveStatus
    {
        /// <summary>The template is not an active template of the sacrament.</summary>
        InvalidTemplate = -1,

        /// <summary>The parish does not exist.</summary>
        NotFound = 0,

        /// <summary>The choice is saved.</summary>
        Done = 1,
    }
}
