namespace CatholicConnect.Donor.Infrastructure.Interfaces.FailedDonationReport
{
    /// <summary>
    /// Data access of the Admin Failed Donations report (Donor.usp_FailedDonationReport_Manage, script 036). The organisation and the user come
    /// from UserContextData inside the implementation.
    /// </summary>
    public interface IFailedDonationReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Online Donations or Check Donations tab (or the export rows) with the count and the Grand Total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Failed Donations report and its export.
        /// Request Flow: FailedDonationReportService -> IFailedDonationReportRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; FailedDonationReportQueryDTOValidator ran before the action.
        /// Business Logic: The tab selects the ActionId; an export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_FailedDonationReport_Manage ActionId 1 (online) or 2 (cheques).
        /// Response Details: A DonationPagedResult of FailedDonationReportRowResult.
        /// </remarks>
        /// <param name="query">The tab, the dates, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows (page 1, at most ReportLimits.ExportMaxRows).</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<FailedDonationReportRowResult>> GetListAsync(FailedDonationReportQueryDTO query, bool isExport);

        #endregion GET Methods
    }
}
