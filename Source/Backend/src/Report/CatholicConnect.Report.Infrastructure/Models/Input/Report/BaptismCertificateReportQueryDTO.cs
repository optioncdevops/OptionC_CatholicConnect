namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The entry of the Baptism Certificate report, read from the report URL of the DevExpress viewer (BaptismCertificate?id=7): the entry identifier
    /// (Parish.Baptism.Id) of its base class. A type of its own so the Baptism Certificate keeps its own validator and message.
    /// </summary>
    public class BaptismCertificateReportQueryDTO: CertificateReportQueryDTO
    {
    }
}
