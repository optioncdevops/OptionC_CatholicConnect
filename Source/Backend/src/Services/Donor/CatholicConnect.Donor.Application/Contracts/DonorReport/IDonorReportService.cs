namespace CatholicConnect.Donor.Application.Contracts.DonorReport
{
    /// <summary>
    /// Business logic of the Donor List report and the Top Donor List with their Excel exports (PHASE.md 1.1 "Donor List (D-B.21)", "Top Donor
    /// List (D-A.21)", "Export and Print"; items D-B.21, D-A.21, D-B.28).
    /// </summary>
    public interface IDonorReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the bounds of the Donor List range filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donated Events Count, Funds Donated and Donor's Association options.
        /// Request Flow: DonorReportController.GetFilters() -> IDonorReportService.GetFiltersAsync() -> IDonorReportRepository.GetFiltersAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls IDonorReportRepository.GetFiltersAsync().
        /// Response Details: Success with the bounds; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the bounds.</returns>
        Task<ResultArgs> GetFiltersAsync();

        /// <summary>
        /// Returns one page of the Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List report.
        /// Request Flow: DonorReportController.GetList() -> IDonorReportService.GetListAsync() -> IDonorReportRepository.GetListAsync().
        /// Validation Details: DonorReportQueryDTOValidator ran before the action.
        /// Business Logic: None.
        /// Repository Interaction: Calls IDonorReportRepository.GetListAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(DonorReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of the Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Donor List.
        /// Request Flow: DonorReportController.Export() -> IDonorReportService.ExportAsync() -> IDonorReportRepository.GetListAsync() and IExcelWorkbookService.
        /// Validation Details: DonorReportQueryDTOValidator ran before the action.
        /// Business Logic: More rows than the cap is refused.
        /// Repository Interaction: Calls IDonorReportRepository.GetListAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The search, sort and the filters (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportAsync(DonorReportQueryDTO query);

        /// <summary>
        /// Returns one page of the Top Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: The Top Donor List.
        /// Request Flow: DonorReportController.GetTopDonors() -> IDonorReportService.GetTopDonorsAsync() -> IDonorReportRepository.GetTopDonorsAsync().
        /// Validation Details: TopDonorQueryDTOValidator ran before the action.
        /// Business Logic: None.
        /// Repository Interaction: Calls IDonorReportRepository.GetTopDonorsAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetTopDonorsAsync(TopDonorQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of the Top Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Top Donor List.
        /// Request Flow: DonorReportController.ExportTopDonors() -> IDonorReportService.ExportTopDonorsAsync() -> IDonorReportRepository.GetTopDonorsAsync() and IExcelWorkbookService.
        /// Validation Details: TopDonorQueryDTOValidator ran before the action.
        /// Business Logic: More rows than the cap is refused.
        /// Repository Interaction: Calls IDonorReportRepository.GetTopDonorsAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportTopDonorsAsync(TopDonorQueryDTO query);

        #endregion GET Methods
    }
}
