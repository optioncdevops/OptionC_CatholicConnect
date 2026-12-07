namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The stored state of a parish certificate template (Parish.usp_CertificateTemplate_Manage ActionId 5): its saved layout, or where an unsaved template starts from.
    /// </summary>
    public class CertificateTemplateLayoutResult
    {
        /// <summary>Gets or sets the template identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the template code ("Custom" + Id).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the code of the built-in layout an unsaved copy starts from ("Standard", "Classic", "Modern"), or null for a blank template.</summary>
        public string? BaseCode { get; set; }

        /// <summary>Gets or sets the saved DevExpress layout (REPX XML), or null until the template is first saved from the designer.</summary>
        public byte[]? Layout { get; set; }
    }
}
