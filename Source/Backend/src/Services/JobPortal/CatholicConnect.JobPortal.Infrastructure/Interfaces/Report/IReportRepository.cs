namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Data access of the poster reports (phase JP9): JobPortal.usp_Report_Manage. The account is always UserContextData.UserId; the procedure re-reads the unit
    /// from it. Each method reads one page or, with isExport, every matching row up to ReportLimits.ExportMaxRows.
    /// </summary>
    public interface IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Job Report.
        /// </summary>
        /// <param name="query">The search, the filters, the sort and the paging.</param>
        /// <param name="isExport">True for every matching row (the page ignored), false for one page.</param>
        /// <returns>The Result, the rows and the total.</returns>
        Task<ReportReadResult<List<JobReportRowResult>>> GetJobReportAsync(JobReportQueryDTO query, bool isExport);

        /// <summary>
        /// Reads the Applicant Report; an export row carries the e-mail allowed by D9-10.5 and no name for a minor.
        /// </summary>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <param name="isExport">True for every matching row (the page ignored), false for one page.</param>
        /// <returns>The Result, the rows and the total.</returns>
        Task<ReportReadResult<List<ApplicantReportExportRowResult>>> GetApplicantReportAsync(ApplicantReportQueryDTO query, bool isExport);

        /// <summary>
        /// Reads the Interview Report; an export row has no name for a minor.
        /// </summary>
        /// <param name="query">The start dates, the filters, the sort and the paging.</param>
        /// <param name="isExport">True for every matching row (the page ignored), false for one page.</param>
        /// <returns>The Result, the rows and the total.</returns>
        Task<ReportReadResult<List<InterviewReportRowResult>>> GetInterviewReportAsync(InterviewReportQueryDTO query, bool isExport);

        /// <summary>
        /// Reads the name of the signed-in poster's unit (the first title line of an export).
        /// </summary>
        /// <returns>The unit name, or null when the account is no longer a current Poster.</returns>
        Task<string?> GetUnitNameAsync();

        #endregion GET Methods
    }
}
