namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The entry of the Baptism Certificate report, read from the report URL of the DevExpress viewer (BaptismCertificate?id=7).
    /// </summary>
    public class BaptismCertificateReportQueryDTO
    {
        /// <summary>Gets or sets the identifier of the baptism entry (Parish.Baptism.Id); 0 when the URL has no valid number.</summary>
        public int Id { get; set; }
    }
}
