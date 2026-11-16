namespace CatholicConnect.Parish.Application.Contracts.Report
{
    /// <summary>
    /// Business logic of the sacramental reports of the Parish microservice: Baptism (feature 79), Holy Eucharist (80), Confirmation (81), Matrimony (82) and
    /// Bereavement And Funeral (83), each read, printed and exported (decisions P74, P78).
    /// </summary>
    public interface ISacramentReportService
    {
        /// <summary>
        /// Returns one page of the baptism report.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetBaptismReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the baptism report ready to print.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintBaptismReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the baptism report as an Excel workbook.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportBaptismReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns one page of the holy eucharist report.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetEucharistReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the holy eucharist report ready to print.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintEucharistReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the holy eucharist report as an Excel workbook.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportEucharistReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns one page of the confirmation report.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetConfirmationReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the confirmation report ready to print.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintConfirmationReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the confirmation report as an Excel workbook.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportConfirmationReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns one page of the matrimony report.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMatrimonyReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the matrimony report ready to print.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintMatrimonyReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the matrimony report as an Excel workbook.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportMatrimonyReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns one page of the bereavement and funeral report.
        /// </summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFuneralReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the bereavement and funeral report ready to print.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintFuneralReportAsync(ReportRangeQueryDTO query);

        /// <summary>
        /// Returns the bereavement and funeral report as an Excel workbook.
        /// </summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportFuneralReportAsync(ReportRangeQueryDTO query);
    }
}
