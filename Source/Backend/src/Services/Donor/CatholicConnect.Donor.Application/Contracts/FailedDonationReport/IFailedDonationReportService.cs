namespace CatholicConnect.Donor.Application.Contracts.FailedDonationReport
{
    /// <summary>
    /// Business logic of the Admin Failed Donations report with its Excel export (PHASE.md 1.1 "Failed Donations, Admin (D-B.25)", owner Q2;
    /// items D-B.25, D-B.28).
    /// </summary>
    public interface IFailedDonationReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Online Donations or Check Donations tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Failed Donations report.
        /// Request Flow: FailedDonationReportController.GetList() -> IFailedDonationReportService.GetListAsync() -> IFailedDonationReportRepository.GetListAsync().
        /// Validation Details: FailedDonationReportQueryDTOValidator ran before the action.
        /// Business Logic: None.
        /// Repository Interaction: Calls IFailedDonationReportRepository.GetListAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the dates, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(FailedDonationReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of one tab of the Failed Donations report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: FailedDonationReportController.Export() -> IFailedDonationReportService.ExportAsync() -> IFailedDonationReportRepository.GetListAsync() and IExcelWorkbookService.
        /// Validation Details: FailedDonationReportQueryDTOValidator ran before the action.
        /// Business Logic: More rows than the cap is refused.
        /// Repository Interaction: Calls IFailedDonationReportRepository.GetListAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the dates, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportAsync(FailedDonationReportQueryDTO query);

        #endregion GET Methods
    }
}
