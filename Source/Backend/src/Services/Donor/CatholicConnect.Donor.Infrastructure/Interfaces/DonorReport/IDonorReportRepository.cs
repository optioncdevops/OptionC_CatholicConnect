namespace CatholicConnect.Donor.Infrastructure.Interfaces.DonorReport
{
    /// <summary>
    /// Data access of the Donor List report and the Top Donor List (Donor.usp_DonorReport_Manage, script 034). The organisation and the user come
    /// from UserContextData inside the implementation.
    /// </summary>
    public interface IDonorReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the bounds of the Donor List range filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donated Events Count, Funds Donated and Donor's Association options.
        /// Request Flow: DonorReportService.GetFiltersAsync() -> IDonorReportRepository.GetFiltersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: In the procedure.
        /// Repository Interaction: Donor.usp_DonorReport_Manage ActionId 1.
        /// Response Details: The bounds.
        /// </remarks>
        /// <returns>The bounds.</returns>
        Task<DonorReportFilterResult> GetFiltersAsync();

        /// <summary>
        /// Returns one page of the Donor List (or the export rows) with the count and the funds total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List report and its export.
        /// Request Flow: DonorReportService.GetListAsync() / ExportAsync() -> IDonorReportRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; DonorReportQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_DonorReport_Manage ActionId 2.
        /// Response Details: A DonationPagedResult of DonorReportRowResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <param name="isExport">True for the export rows (page 1, at most ReportLimits.ExportMaxRows).</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<DonorReportRowResult>> GetListAsync(DonorReportQueryDTO query, bool isExport);

        /// <summary>
        /// Returns one page of the Top Donor List (or the export rows) with the count and the two totals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Top Donor List and its export.
        /// Request Flow: DonorReportService.GetTopDonorsAsync() / ExportTopDonorsAsync() -> IDonorReportRepository.GetTopDonorsAsync() -> SQL Server.
        /// Validation Details: None; TopDonorQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_DonorReport_Manage ActionId 3.
        /// Response Details: A TopDonorPagedResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <param name="isExport">True for the export rows (page 1, at most ReportLimits.ExportMaxRows).</param>
        /// <returns>The page.</returns>
        Task<TopDonorPagedResult> GetTopDonorsAsync(TopDonorQueryDTO query, bool isExport);

        #endregion GET Methods
    }
}
