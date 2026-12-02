namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The parish certificate template a report URL names: the sacrament of the certificate (from the report name) and the template code (the "template"
    /// parameter, "Custom" + Id). Built by LayoutFactory from the URL; the parish is never part of it (the repository takes it from UserContextData).
    /// </summary>
    public class CertificateLayoutQueryDTO
    {
        /// <summary>Gets or sets the sacrament: 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony; 0 when the report name is not a certificate.</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the template code (for example "Custom100001").</summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// The layout of a parish certificate template the designer saves (CertificateDesignerController, ViewerLayoutStore.SetDataAsync), after
    /// CertificateLayoutDraftValidator accepted the design.
    /// </summary>
    public class CertificateLayoutDTO: CertificateLayoutQueryDTO
    {
        /// <summary>Gets or sets the DevExpress layout (REPX XML) of the design.</summary>
        public byte[] Layout { get; set; } = [];
    }
}
