namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the family statistics and the ministry reports of the Parish microservice (Parish.usp_Report_FamilyStatistics, Parish.usp_Report_Ministry).
    /// </summary>
    public interface IParishReportRepository
    {
        /// <summary>
        /// Reads the lists of the family statistics filters.
        /// </summary>
        /// <returns>The years and the churches.</returns>
        Task<FamilyStatisticsOptionsResult> GetFamilyStatisticsOptionsAsync();

        /// <summary>
        /// Reads the family statistics of a year.
        /// </summary>
        /// <param name="query">The year and the church.</param>
        /// <returns>The statistics, or null when the church is neither the parish nor one of its mission parishes.</returns>
        Task<FamilyStatisticsResult?> GetFamilyStatisticsAsync(FamilyStatisticsQueryDTO query);

        /// <summary>
        /// Reads the live ministries of a kind.
        /// </summary>
        /// <param name="kind">The ministry kind.</param>
        /// <returns>The ministries by name.</returns>
        Task<List<LookupResult>> GetMinistryOptionsAsync(MinistryKind kind);

        /// <summary>
        /// Reads one page of the ministry members report.
        /// </summary>
        /// <param name="query">The kind, the ministry, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryMemberReportResult>> GetMinistryMembersAsync(MinistryMemberReportQueryDTO query);

        /// <summary>
        /// Reads one page of the parish ministries report.
        /// </summary>
        /// <param name="query">The kind, the paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MinistryReportResult>> GetMinistriesAsync(MinistryReportQueryDTO query);
    }
}
