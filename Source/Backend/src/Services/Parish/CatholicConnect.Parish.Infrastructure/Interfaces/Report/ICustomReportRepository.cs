namespace CatholicConnect.Parish.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the custom reports of the Parish microservice (Parish.usp_CustomReport_Manage and Parish.usp_CustomReport_Run).
    /// </summary>
    public interface ICustomReportRepository
    {
        /// <summary>
        /// Reads the catalogue columns of a report type.
        /// </summary>
        /// <param name="reportType">The report type.</param>
        /// <returns>The columns by category and order.</returns>
        Task<List<CustomReportColumnResult>> GetColumnsAsync(CustomReportType reportType);

        /// <summary>
        /// Reads one page of the live custom reports of the parish.
        /// </summary>
        /// <param name="query">The paging, the search and the sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CustomReportListResult>> GetReportsAsync(CustomReportListQueryDTO query);

        /// <summary>
        /// Reads one custom report of the parish with its columns.
        /// </summary>
        /// <param name="id">The report identifier.</param>
        /// <returns>The report, or null.</returns>
        Task<CustomReportResult?> GetReportAsync(int id);

        /// <summary>
        /// Adds a custom report.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome row.</returns>
        Task<CustomReportSaveResult> AddReportAsync(CustomReportDTO input);

        /// <summary>
        /// Updates a custom report.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<CustomReportSaveResult> UpdateReportAsync(CustomReportUpdateDTO input);

        /// <summary>
        /// Deletes (soft delete) a custom report.
        /// </summary>
        /// <param name="id">The report identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<CustomReportSaveResult> DeleteReportAsync(int id);

        /// <summary>
        /// Runs a report: the columns of a type in order, a page of rows and the total count.
        /// </summary>
        /// <param name="reportType">The report type.</param>
        /// <param name="columnIds">The chosen catalogue columns, in order.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="pageSize">The page size.</param>
        /// <returns>The page.</returns>
        Task<CustomReportDataResult> RunAsync(CustomReportType reportType, IReadOnlyList<int> columnIds, int pageNumber, int pageSize);
    }
}
