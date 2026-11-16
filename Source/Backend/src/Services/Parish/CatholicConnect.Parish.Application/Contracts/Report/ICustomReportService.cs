namespace CatholicConnect.Parish.Application.Contracts.Report
{
    /// <summary>
    /// Business logic of the custom reports of the Parish microservice (feature 70, decision P73): the column catalogue, the saved reports, the preview, the run,
    /// the print and the Excel export.
    /// </summary>
    public interface ICustomReportService
    {
        /// <summary>
        /// Returns the catalogue columns of a report type.
        /// </summary>
        /// <param name="reportType">The report type.</param>
        /// <returns>ResultArgs containing the columns.</returns>
        Task<ResultArgs> GetColumnsAsync(CustomReportType reportType);

        /// <summary>
        /// Returns one page of the parish's custom reports.
        /// </summary>
        /// <param name="query">The paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReportsAsync(CustomReportListQueryDTO query);

        /// <summary>
        /// Returns one custom report with its columns.
        /// </summary>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetReportAsync(int id);

        /// <summary>
        /// Saves a new custom report.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs containing the new identifier.</returns>
        Task<ResultArgs> SaveReportAsync(CustomReportDTO input);

        /// <summary>
        /// Updates a custom report.
        /// </summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateReportAsync(CustomReportUpdateDTO input);

        /// <summary>
        /// Deletes a custom report.
        /// </summary>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteReportAsync(int id);

        /// <summary>
        /// Returns one page of a report that is not saved yet.
        /// </summary>
        /// <param name="query">The type, the columns and the page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> PreviewReportAsync(CustomReportPreviewQueryDTO query);

        /// <summary>
        /// Returns one page of a saved report.
        /// </summary>
        /// <param name="query">The report and the page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> RunReportAsync(CustomReportRunQueryDTO query);

        /// <summary>
        /// Returns a saved report ready to print.
        /// </summary>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintReportAsync(int id);

        /// <summary>
        /// Returns a saved report as an Excel workbook.
        /// </summary>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportReportAsync(int id);
    }
}
