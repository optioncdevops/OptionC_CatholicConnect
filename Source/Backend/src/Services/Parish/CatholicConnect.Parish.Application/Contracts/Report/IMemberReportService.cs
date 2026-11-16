namespace CatholicConnect.Parish.Application.Contracts.Report
{
    /// <summary>
    /// Business-logic contract of the member reports of the Parish microservice (features 72, 74, 96, 77): one page of each report, the report ready to print with
    /// the parish letterhead (at most ReportLimits.PrintRowsMax rows) and the report as an Excel workbook (at most ReportLimits.ExportRowsMax rows), decision P74.
    /// </summary>
    public interface IMemberReportService
    {
        /// <summary>Returns one page of the birthday report.</summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetBirthdaysAsync(ReportRangeQueryDTO query);

        /// <summary>Returns the birthday report ready to print.</summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintBirthdaysAsync(ReportRangeQueryDTO query);

        /// <summary>Returns the birthday report as an Excel workbook.</summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportBirthdaysAsync(ReportRangeQueryDTO query);

        /// <summary>Returns one page of the registered member report.</summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRegisteredMembersAsync(ReportRangeQueryDTO query);

        /// <summary>Returns the registered member report ready to print.</summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintRegisteredMembersAsync(ReportRangeQueryDTO query);

        /// <summary>Returns the registered member report as an Excel workbook.</summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportRegisteredMembersAsync(ReportRangeQueryDTO query);

        /// <summary>Returns one page of the parish member report.</summary>
        /// <param name="query">The filters, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetParishMembersAsync(ParishMemberReportQueryDTO query);

        /// <summary>Returns the parish member report ready to print.</summary>
        /// <param name="query">The filters, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintParishMembersAsync(ParishMemberReportQueryDTO query);

        /// <summary>Returns the parish member report as an Excel workbook.</summary>
        /// <param name="query">The filters, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportParishMembersAsync(ParishMemberReportQueryDTO query);

        /// <summary>Returns one page of the member notes report.</summary>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMemberNotesAsync(ReportRangeQueryDTO query);

        /// <summary>Returns the member notes report ready to print.</summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        Task<ResultArgs> PrintMemberNotesAsync(ReportRangeQueryDTO query);

        /// <summary>Returns the member notes report as an Excel workbook.</summary>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportMemberNotesAsync(ReportRangeQueryDTO query);
    }
}
