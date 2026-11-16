namespace CatholicConnect.Parish.Application.Contracts.AuditReport
{
    /// <summary>
    /// Business logic of the audit report of the Parish microservice (menu "Audit Report", feature 88); every method returns a ResultArgs with an explicit status
    /// and a catalog message.
    /// </summary>
    public interface IAuditReportService
    {
        /// <summary>Returns the counts of the parish per year.</summary>
        /// <param name="query">The years and the category.</param>
        /// <returns>ResultArgs containing one row per year.</returns>
        Task<ResultArgs> GetYearlyAsync(AuditReportQueryDTO query);
    }
}
