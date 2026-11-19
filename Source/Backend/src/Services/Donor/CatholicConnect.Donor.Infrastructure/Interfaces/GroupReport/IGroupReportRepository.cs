namespace CatholicConnect.Donor.Infrastructure.Interfaces.GroupReport
{
    /// <summary>
    /// Data access of the Donor Groups report (Donor.usp_GroupReport_Manage, script 037). The organisation and the user come from UserContextData
    /// inside the implementation; a group of another organisation answers null.
    /// </summary>
    public interface IGroupReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the groups of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group filter (All, Family Groups, Friends Groups).
        /// Request Flow: GroupReportService.GetGroupsAsync() -> IGroupReportRepository.GetGroupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The organisation's not-deleted, not-OptionC groups by name.
        /// Repository Interaction: Donor.usp_GroupReport_Manage ActionId 1.
        /// Response Details: The groups.
        /// </remarks>
        /// <returns>The groups.</returns>
        Task<List<GroupReportPickerResult>> GetGroupsAsync();

        /// <summary>
        /// Returns one page of the Donor Groups report (or the export rows), or null when the group is not one of the picker's.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Groups report and its export.
        /// Request Flow: GroupReportService -> IGroupReportRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; GroupReportQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with the export cap.
        /// Repository Interaction: Donor.usp_GroupReport_Manage ActionId 2.
        /// Response Details: A PagedResult of GroupReportRowResult, or null.
        /// </remarks>
        /// <param name="query">The group, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows (page 1, at most ReportLimits.ExportMaxRows).</param>
        /// <returns>The page, or null.</returns>
        Task<PagedResult<GroupReportRowResult>?> GetListAsync(GroupReportQueryDTO query, bool isExport);

        #endregion GET Methods
    }
}
