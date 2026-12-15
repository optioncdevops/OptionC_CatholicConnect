namespace CatholicConnect.Diocese.Infrastructure.Models.Output.CertificateTemplate
{
    /// <summary>
    /// The identity of a certificate template: its identifier and its code (the Report API designer and viewer address a template by sacrament and code).
    /// </summary>
    public class CertificateTemplateIdentityResult
    {
        /// <summary>Gets or sets the template identifier (Parish.CertificateTemplate.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the template code (Standard, Classic, Modern, or Custom{Id}).</summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// One certificate template on the diocese Report Settings page (Diocese.usp_CertificateTemplate_Manage ActionId 1): a built-in one or the diocese's own.
    /// </summary>
    public class CertificateTemplateResult: CertificateTemplateIdentityResult
    {
        /// <summary>Gets or sets the sacrament (a CertificateSacrament value).</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the sacrament's built-in default.</summary>
        public bool IsDefault { get; set; }

        /// <summary>Gets or sets a value indicating whether the template is the diocese's own (it can be edited, designed and deleted).</summary>
        public bool IsCustom { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese set this template for all its parishes.</summary>
        public bool IsSetForAllParishes { get; set; }

        /// <summary>Gets or sets a value indicating whether the template has a banner image.</summary>
        public bool HasBanner { get; set; }

        /// <summary>Gets or sets the built-in code the template started from (its tile shows that picture when it has no banner), or null.</summary>
        public string? BaseCode { get; set; }

        /// <summary>Gets or sets when the template was last changed (UTC).</summary>
        public DateTime? ModifiedAt { get; set; }
    }

    /// <summary>
    /// The outcome of a change of Diocese.usp_CertificateTemplate_Manage, read as CertificateTemplateSaveStatus.
    /// </summary>
    public class CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the outcome code (1 done, 0 not found, -1 template not available, -2 name used).</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome of a change that replaces or clears a banner (set banner, remove banner, delete), with the file the template held before.
    /// </summary>
    public class CertificateTemplateBannerResult: CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the banner file the template named before the change (the service removes it), or null.</summary>
        public string? PreviousBannerFileName { get; set; }
    }

    /// <summary>
    /// The outcome of the create (ActionId 2): the new template and, for a copy, the banner file of the source the service copies.
    /// </summary>
    public class CertificateTemplateCreateResult: CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the new template identifier (null unless done).</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the new template code (null unless done).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the banner file of the copied template, or null (a blank template or a source without banner).</summary>
        public string? SourceBannerFileName { get; set; }
    }

    /// <summary>
    /// The outcome codes of Diocese.usp_CertificateTemplate_Manage. The values are returned by the procedure: never renumber them.
    /// </summary>
    public enum CertificateTemplateSaveStatus
    {
        /// <summary>The name is used by another active template of the diocese for the sacrament.</summary>
        NameExists = -2,

        /// <summary>The template (or the template to copy) is not a visible active template of the sacrament.</summary>
        InvalidTemplate = -1,

        /// <summary>No such diocese or diocese template.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1,
    }
}
