namespace CatholicConnect.Parish.Infrastructure.Models.Output.CertificateTemplate
{
    /// <summary>
    /// The sacrament and the template code of a certificate template; the base of the list row.
    /// </summary>
    public class CertificateTemplateCodeResult
    {
        /// <summary>Gets or sets the sacrament (CertificateSacrament).</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template code, the value of the Report API's "template" URL parameter (for example "Standard", or "Custom100001" for a parish template).</summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// One certificate template the parish sees (Parish.usp_CertificateTemplate_Manage ActionId 1): a built-in template or one of the parish's own.
    /// </summary>
    public class CertificateTemplateResult: CertificateTemplateCodeResult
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

        /// <summary>Gets or sets a value indicating whether the template belongs to the parish (designed in the Report API designer; it may be renamed, designed and deleted).</summary>
        public bool IsCustom { get; set; }

        /// <summary>Gets or sets a value indicating whether the template belongs to the parish's diocese (read only for the parish: it can be used or copied).</summary>
        public bool IsDiocese { get; set; }

        /// <summary>Gets or sets a value indicating whether the parish prints this template because its diocese set it for all its parishes (the parish has no own choice).</summary>
        public bool IsSetByDiocese { get; set; }

        /// <summary>Gets or sets the built-in code a parish or diocese template started from (its tile shows that picture when it has no banner), or null.</summary>
        public string? BaseCode { get; set; }

        /// <summary>Gets or sets a value indicating whether a parish template has a banner image (its tile shows it; GetCertificateTemplateBanner serves it).</summary>
        public bool HasBanner { get; set; }

        /// <summary>Gets or sets when a parish template was last changed (UTC), or null for a built-in template.</summary>
        public DateTime? ModifiedAt { get; set; }
    }

    /// <summary>
    /// The outcome of a save or rename (Parish.usp_CertificateTemplate_Manage ActionId 2, 7), read as CertificateTemplateSaveStatus.
    /// </summary>
    public class CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the outcome: 1 done, 0 not found (the parish or the parish template), -1 the template is not available, -2 the name is used.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome of a delete or a banner change (Parish.usp_CertificateTemplate_Manage ActionId 8, 10, 11): the banner file the template held before, which the
    /// service removes from the file folder once the row no longer names it.
    /// </summary>
    public class CertificateTemplateBannerResult: CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the banner file name the template held before the change, or null when it had none.</summary>
        public string? PreviousBannerFileName { get; set; }
    }

    /// <summary>
    /// The outcome of a create (Parish.usp_CertificateTemplate_Manage ActionId 4): the new template's identifier and code when Result is 1.
    /// </summary>
    public class CertificateTemplateCreateResult: CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the identifier of the new template, or null when it was not created.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the code of the new template ("Custom" + Id), the value the Report API designer and the certificate pages send as "template"; null when it was not created.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the banner file of the copied template, or null: the service copies it to a file of the new template.</summary>
        public string? SourceBannerFileName { get; set; }
    }

    /// <summary>
    /// The outcomes of Parish.usp_CertificateTemplate_Manage ActionId 2, 4, 7, 8, 10 and 11.
    /// </summary>
    public enum CertificateTemplateSaveStatus
    {
        /// <summary>The name is already used by another active template of the parish for the sacrament (create, rename).</summary>
        NameExists = -2,

        /// <summary>The template (to choose or to copy) is not an active template of the sacrament that the parish sees.</summary>
        InvalidTemplate = -1,

        /// <summary>The parish (save, create) or the active parish template (rename, delete, banner change; a removal also when it has no banner) does not exist.</summary>
        NotFound = 0,

        /// <summary>The change is saved.</summary>
        Done = 1,
    }
}
