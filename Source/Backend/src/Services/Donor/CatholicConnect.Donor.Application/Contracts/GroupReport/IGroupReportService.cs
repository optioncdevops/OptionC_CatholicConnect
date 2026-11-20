namespace CatholicConnect.Donor.Application.Contracts.GroupReport
{
    /// <summary>
    /// Business logic of the Donor Groups report with its Excel export (PHASE.md 1.1 "Donor Groups (D-B.27)"; items D-B.27, D-B.28).
    /// </summary>
    public interface IGroupReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the groups of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group filter.
        /// Request Flow: GroupReportController.GetGroups() -> IGroupReportService.GetGroupsAsync() -> IGroupReportRepository.GetGroupsAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls IGroupReportRepository.GetGroupsAsync().
        /// Response Details: Success with the groups; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the groups.</returns>
        Task<ResultArgs> GetGroupsAsync();

        /// <summary>
        /// Returns one page of the Donor Groups report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Groups report.
        /// Request Flow: GroupReportController.GetList() -> IGroupReportService.GetListAsync() -> IGroupReportRepository.GetListAsync().
        /// Validation Details: GroupReportQueryDTOValidator ran before the action.
        /// Business Logic: A group of another organisation is NotFound.
        /// Repository Interaction: Calls IGroupReportRepository.GetListAsync().
        /// Response Details: Success with the page; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The group, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(GroupReportQueryDTO query);

        /// <summary>
        /// Builds the Excel workbook of the Donor Groups report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel.
        /// Request Flow: GroupReportController.Export() -> IGroupReportService.ExportAsync() -> IGroupReportRepository.GetListAsync() and IExcelWorkbookService.
        /// Validation Details: GroupReportQueryDTOValidator ran before the action.
        /// Business Logic: NotFound as the list; more rows than the cap is refused.
        /// Repository Interaction: Calls IGroupReportRepository.GetListAsync() for the export rows.
        /// Response Details: Success with a FileDownloadResult; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">The group, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> ExportAsync(GroupReportQueryDTO query);

        #endregion GET Methods
    }
}
