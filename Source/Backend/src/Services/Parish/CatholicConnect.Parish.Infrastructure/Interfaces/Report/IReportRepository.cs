namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the report outputs of the Parish microservice shared by every report (decision P74): the letterhead of a print or an export.
    /// </summary>
    public interface IReportRepository
    {
        /// <summary>
        /// Reads the letterhead of the signed-in user's parish and the caller's name.
        /// </summary>
        /// <returns>The letterhead, or null when the parish is gone.</returns>
        Task<ReportHeaderResult?> GetHeaderAsync();
    }
}
