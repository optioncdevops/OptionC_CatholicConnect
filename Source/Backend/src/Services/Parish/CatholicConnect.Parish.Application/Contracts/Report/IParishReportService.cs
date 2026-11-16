namespace CatholicConnect.Parish.Application.Contracts.Report
{
    /// <summary>
    /// Business logic of the family statistics (feature 73), the ministry members report (95) and the parish ministries report (97) of the Parish microservice.
    /// </summary>
    public interface IParishReportService
    {
        /// <summary>
        /// Returns the lists of the family statistics filters.
        /// </summary>
        /// <returns>ResultArgs containing the years and the churches.</returns>
        Task<ResultArgs> GetFamilyStatisticsOptionsAsync();

        /// <summary>
        /// Returns the family statistics of a year.
        /// </summary>
        /// <param name="query">The year and the church.</param>
        /// <returns>ResultArgs containing the statistics.</returns>
        Task<ResultArgs> GetFamilyStatisticsAsync(FamilyStatisticsQueryDTO query);

        /// <summary>
        /// Returns the family statistics of a year ready to print.
        /// </summary>
        /// <param name="query">The year and the church.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintFamilyStatisticsAsync(FamilyStatisticsQueryDTO query);

        /// <summary>
        /// Returns the family statistics of a year as an Excel workbook.
        /// </summary>
        /// <param name="query">The year and the church.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportFamilyStatisticsAsync(FamilyStatisticsQueryDTO query);

        /// <summary>
        /// Returns the ministries of a kind for the ministry members report.
        /// </summary>
        /// <param name="kind">The ministry kind.</param>
        /// <returns>ResultArgs containing the ministries.</returns>
        Task<ResultArgs> GetMinistryOptionsAsync(MinistryKind kind);

        /// <summary>
        /// Returns one page of the ministry members report.
        /// </summary>
        /// <param name="query">The kind, the ministry, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMinistryMembersAsync(MinistryMemberReportQueryDTO query);

        /// <summary>
        /// Returns the ministry members report ready to print.
        /// </summary>
        /// <param name="query">The kind, the ministry, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintMinistryMembersAsync(MinistryMemberReportQueryDTO query);

        /// <summary>
        /// Returns the ministry members report as an Excel workbook.
        /// </summary>
        /// <param name="query">The kind, the ministry, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportMinistryMembersAsync(MinistryMemberReportQueryDTO query);

        /// <summary>
        /// Returns one page of the parish ministries report.
        /// </summary>
        /// <param name="query">The kind, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMinistriesAsync(MinistryReportQueryDTO query);

        /// <summary>
        /// Returns the parish ministries report ready to print.
        /// </summary>
        /// <param name="query">The kind, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintMinistriesAsync(MinistryReportQueryDTO query);

        /// <summary>
        /// Returns the parish ministries report as an Excel workbook.
        /// </summary>
        /// <param name="query">The kind, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportMinistriesAsync(MinistryReportQueryDTO query);
    }
}
