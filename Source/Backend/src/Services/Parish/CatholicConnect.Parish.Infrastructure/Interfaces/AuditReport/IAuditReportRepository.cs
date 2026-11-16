namespace CatholicConnect.Parish.Infrastructure.Interfaces.AuditReport
{
    /// <summary>
    /// Data access of the audit report of the Parish microservice (Parish.usp_AuditReport_Yearly); the parish is the token's.
    /// </summary>
    public interface IAuditReportRepository
    {
        /// <summary>Reads the counts of the parish per year.</summary>
        /// <param name="query">The years and the category.</param>
        /// <returns>One row per year, in order.</returns>
        Task<List<AuditReportYearResult>> GetYearlyAsync(AuditReportQueryDTO query);
    }
}
