namespace CatholicConnect.Donor.Application.Contracts.DonationReport
{
    /// <summary>
    /// Business logic of the donation reports with their Excel exports: Event Based, Organization Based, Donation By Family, Donation By
    /// Individuals (PHASE.md 1.1; items D-B.22, D-B.23, D-B.24, D-B.28).
    /// </summary>
    public interface IDonationReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Event Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Based Donation report.
        /// Request Flow: DonationReportController.GetEventBased() -> IDonationReportService.GetEventBasedAsync() -> IDonationReportRepository.GetEventBasedAsync().
        /// Validation Details: EventBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: An event of another organisation is NotFound.
        /// Repository Interaction: Calls IDonationReportRepository.GetEventBasedAsync().
        /// Response Details: Success with the page; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging and search.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetEventBasedAsync(EventBasedReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of the Event Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: DonationReportController.ExportEventBased() -> IDonationReportService.ExportEventBasedAsync() -> IDonationReportRepository.GetEventBasedAsync() and IExcelWorkbookService.
        /// Validation Details: EventBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: NotFound as the list; more rows than the cap is refused.
        /// Repository Interaction: Calls IDonationReportRepository.GetEventBasedAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab and the filters (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportEventBasedAsync(EventBasedReportQueryDTO query);

        /// <summary>
        /// Returns one page of the Organization Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Based Donation report.
        /// Request Flow: DonationReportController.GetOrganizationBased() -> IDonationReportService.GetOrganizationBasedAsync() -> IDonationReportRepository.GetOrganizationBasedAsync().
        /// Validation Details: OrganizationBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: A category of another organisation is NotFound.
        /// Repository Interaction: Calls IDonationReportRepository.GetOrganizationBasedAsync().
        /// Response Details: Success with the page; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging and search.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetOrganizationBasedAsync(OrganizationBasedReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of the Organization Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: DonationReportController.ExportOrganizationBased() -> IDonationReportService.ExportOrganizationBasedAsync() -> IDonationReportRepository.GetOrganizationBasedAsync() and IExcelWorkbookService.
        /// Validation Details: OrganizationBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: NotFound as the list; more rows than the cap is refused.
        /// Repository Interaction: Calls IDonationReportRepository.GetOrganizationBasedAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab and the filters (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportOrganizationBasedAsync(OrganizationBasedReportQueryDTO query);

        /// <summary>
        /// Returns one page of Donation By Family.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Family.
        /// Request Flow: DonationReportController.GetFamily() -> IDonationReportService.GetFamilyAsync() -> IDonationReportRepository.GetFamilyAsync().
        /// Validation Details: FamilyReportQueryDTOValidator ran before the action.
        /// Business Logic: A family group that is not the organisation's is NotFound.
        /// Repository Interaction: Calls IDonationReportRepository.GetFamilyAsync().
        /// Response Details: Success with the page; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the group, the dates, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetFamilyAsync(FamilyReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of Donation By Family.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: DonationReportController.ExportFamily() -> IDonationReportService.ExportFamilyAsync() -> IDonationReportRepository.GetFamilyAsync() and IExcelWorkbookService.
        /// Validation Details: FamilyReportQueryDTOValidator ran before the action.
        /// Business Logic: NotFound as the list; more rows than the cap is refused.
        /// Repository Interaction: Calls IDonationReportRepository.GetFamilyAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the group, the dates, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportFamilyAsync(FamilyReportQueryDTO query);

        /// <summary>
        /// Returns one page of Donation By Individuals.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Individuals.
        /// Request Flow: DonationReportController.GetIndividual() -> IDonationReportService.GetIndividualAsync() -> IDonationReportRepository.GetIndividualAsync().
        /// Validation Details: IndividualReportQueryDTOValidator ran before the action.
        /// Business Logic: A donor who is not a member of the organisation is NotFound.
        /// Repository Interaction: Calls IDonationReportRepository.GetIndividualAsync().
        /// Response Details: Success with the page; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the donor, the dates, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetIndividualAsync(IndividualReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of Donation By Individuals.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: DonationReportController.ExportIndividual() -> IDonationReportService.ExportIndividualAsync() -> IDonationReportRepository.GetIndividualAsync() and IExcelWorkbookService.
        /// Validation Details: IndividualReportQueryDTOValidator ran before the action.
        /// Business Logic: NotFound as the list; more rows than the cap is refused.
        /// Repository Interaction: Calls IDonationReportRepository.GetIndividualAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, the donor, the dates, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportIndividualAsync(IndividualReportQueryDTO query);

        #endregion GET Methods
    }
}
