namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The entry of a sacrament certificate, read from the report URL of the DevExpress viewer (for example ConfirmationCertificate?id=7). The Confirmation,
    /// First Holy Communion and Holy Matrimony certificates take it as it is; the Baptism Certificate inherits it.
    /// </summary>
    public class CertificateReportQueryDTO
    {
        /// <summary>Gets or sets the identifier of the register entry; 0 when the URL has no valid number.</summary>
        public int Id { get; set; }
    }
}
