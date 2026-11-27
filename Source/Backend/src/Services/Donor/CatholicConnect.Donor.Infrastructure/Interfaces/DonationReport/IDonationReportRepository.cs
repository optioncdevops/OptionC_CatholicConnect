namespace CatholicConnect.Donor.Infrastructure.Interfaces.DonationReport
{
    /// <summary>
    /// Data access of the donation reports: Event Based, Organization Based, Donation By Family, Donation By Individuals
    /// (Donor.usp_DonationReport_Manage, script 035). The organisation and the user come from UserContextData inside the implementation; a picked
    /// event, category, family group or donor of another organisation answers null.
    /// </summary>
    public interface IDonationReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Event Based Donation report (or the export rows), or null when the event is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Based Donation report and its export.
        /// Request Flow: DonationReportService -> IDonationReportRepository.GetEventBasedAsync() -> SQL Server.
        /// Validation Details: None; EventBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 1.
        /// Response Details: A DonationPagedResult of EventBasedReportRowResult, or null.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging and search.</param>
        /// <param name="isExport">True for the export rows (page 1, at most ReportLimits.ExportMaxRows).</param>
        /// <returns>The page, or null.</returns>
        Task<DonationPagedResult<EventBasedReportRowResult>?> GetEventBasedAsync(EventBasedReportQueryDTO query, bool isExport);

        /// <summary>
        /// Returns one page of the Organization Based Donation report (or the export rows), or null when the category is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Based Donation report and its export.
        /// Request Flow: DonationReportService -> IDonationReportRepository.GetOrganizationBasedAsync() -> SQL Server.
        /// Validation Details: None; OrganizationBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 2.
        /// Response Details: A DonationPagedResult of OrganizationBasedReportRowResult, or null.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging and search.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        Task<DonationPagedResult<OrganizationBasedReportRowResult>?> GetOrganizationBasedAsync(OrganizationBasedReportQueryDTO query, bool isExport);

        /// <summary>
        /// Returns one page of Donation By Family (or the export rows), or null when the family group is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Family and its export.
        /// Request Flow: DonationReportService -> IDonationReportRepository.GetFamilyAsync() -> SQL Server.
        /// Validation Details: None; FamilyReportQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 3.
        /// Response Details: A DonationPagedResult of FamilyReportRowResult, or null.
        /// </remarks>
        /// <param name="query">The tab, the group, the dates, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        Task<DonationPagedResult<FamilyReportRowResult>?> GetFamilyAsync(FamilyReportQueryDTO query, bool isExport);

        /// <summary>
        /// Returns one page of Donation By Individuals (or the export rows), or null when the donor is not a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Individuals and its export.
        /// Request Flow: DonationReportService -> IDonationReportRepository.GetIndividualAsync() -> SQL Server.
        /// Validation Details: None; IndividualReportQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 4.
        /// Response Details: A DonationPagedResult of DonationReportRowResult, or null.
        /// </remarks>
        /// <param name="query">The tab, the donor, the dates, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        Task<DonationPagedResult<DonationReportRowResult>?> GetIndividualAsync(IndividualReportQueryDTO query, bool isExport);

        #endregion GET Methods
    }
}
