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

        /// <summary>Gets or sets a value indicating whether the template is the parish's own (it may be deleted), not a catalog layout.</summary>
        public bool IsCustom { get; set; }

        /// <summary>Gets or sets a value indicating whether the template has a preview image (GetCertificateTemplateImage serves it).</summary>
        public bool HasImage { get; set; }
    }

    /// <summary>
    /// The outcome of a save, an add or a delete (Parish.usp_CertificateTemplate_Manage ActionId 2, 4 and 6), read as CertificateTemplateSaveStatus
    /// (an add answers the new identifier when it is positive).
    /// </summary>
    public class CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the outcome: the new id after an add (positive), 1 done, 0 not found, -1 the template is not valid for the sacrament, -2 the name exists.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome of a custom template delete (Parish.usp_CertificateTemplate_Manage ActionId 6): the result and the stored image name the service removes.
    /// </summary>
    public class CertificateTemplateDeleteResult: CertificateTemplateSaveResult
    {
        /// <summary>Gets or sets the stored file name of the deleted template's image, or null when nothing was deleted.</summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// The file names of a template's preview image (Parish.usp_CertificateTemplate_Manage ActionId 5), for the image answer.
    /// </summary>
    public class CertificateTemplateFileResult
    {
        /// <summary>Gets or sets the name the image is stored under in the certificate template folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name the image was uploaded under.</summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcomes of Parish.usp_CertificateTemplate_Manage ActionId 2, 4 and 6.
    /// </summary>
    public enum CertificateTemplateSaveStatus
    {
        /// <summary>The parish already has a template of that name for the sacrament.</summary>
        DuplicateName = -2,

        /// <summary>The template is not an active template of the sacrament.</summary>
        InvalidTemplate = -1,

        /// <summary>The parish, or the custom template in the parish, does not exist.</summary>
        NotFound = 0,

        /// <summary>The choice is saved or the custom template is deleted.</summary>
        Done = 1,
    }
}
