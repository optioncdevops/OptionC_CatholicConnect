namespace CatholicConnect.JobPortal.Application.Contracts.Report
{
    /// <summary>
    /// The three poster reports (phase JP9, PHASE.md B3 to B6, D9-9 to D9-14): one server page each, and the export of the same filter as an .xlsx file.
    /// </summary>
    public interface IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Job Report.
        /// </summary>
        /// <param name="query">The search, the filters, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of JobReportRowResult, or the refusal.</returns>
        Task<ResultArgs> GetJobReportAsync(JobReportQueryDTO query);

        /// <summary>
        /// Returns the Job Report of the same filter as an Excel workbook.
        /// </summary>
        /// <param name="query">The search, the filters and the sort (the page is ignored).</param>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        Task<ResultArgs> ExportJobReportAsync(JobReportQueryDTO query);

        /// <summary>
        /// Returns one page of the Applicant Report.
        /// </summary>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of ApplicantReportRowResult, or the refusal.</returns>
        Task<ResultArgs> GetApplicantReportAsync(ApplicantReportQueryDTO query);

        /// <summary>
        /// Returns the Applicant Report of the same filter as an Excel workbook.
        /// </summary>
        /// <param name="query">The job, the filters, the search and the sort (the page is ignored).</param>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        Task<ResultArgs> ExportApplicantReportAsync(ApplicantReportQueryDTO query);

        /// <summary>
        /// Returns one page of the Interview Report.
        /// </summary>
        /// <param name="query">The start dates, the filters, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of InterviewReportRowResult, or the refusal.</returns>
        Task<ResultArgs> GetInterviewReportAsync(InterviewReportQueryDTO query);

        /// <summary>
        /// Returns the Interview Report of the same filter as an Excel workbook.
        /// </summary>
        /// <param name="query">The start dates, the filters and the sort (the page is ignored).</param>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        Task<ResultArgs> ExportInterviewReportAsync(InterviewReportQueryDTO query);

        #endregion GET Methods
    }
}
