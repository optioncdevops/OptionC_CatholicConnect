namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationReport
{
    /// <summary>
    /// Repository contract of the congregation reports (Religious Congregations RC9, dbo.usp_CongregationReport_Get). The Diocese methods read the diocese of the signed-in staff user;
    /// the Portal methods read the congregation, province and house of the signed-in Congregation portal account. Both scopes come from UserContextData, never from the query.
    /// </summary>
    public interface ICongregationReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the summary report of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Summary tab of the Congregation Report.
        /// Request Flow: ICongregationReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetSummaryListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: One row per presence of the diocese (type and presence filters, presence status).
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 1.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationSummaryResult>> GetSummaryListAsync(CongregationSummaryQueryDTO query);

        /// <summary>
        /// Reads one page of the members of the signed-in user's diocese who are away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away &amp; Overdue tab of the Congregation Report.
        /// Request Flow: ICongregationReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetAwayMemberListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Open absences started on or before today; status and abroad filters.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 2.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationAwayMemberResult>> GetAwayMemberListAsync(CongregationAwayQueryDTO query);

        /// <summary>
        /// Reads one page of the temporary assignments of the signed-in user's diocese that end within the window or are overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments Ending tab of the Congregation Report.
        /// Request Flow: ICongregationReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetAssignmentEndingListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Open temporary assignments whose expected end is on or before today plus the window.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 3.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationAssignmentEndingResult>> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query);

        /// <summary>
        /// Reads one page of the houses of the congregations of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses tab of the Congregation Report.
        /// Request Flow: ICongregationReportService.GetHouseListAsync() -> ICongregationReportRepository.GetHouseListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Houses of the presences of the diocese; active filter.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 4.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationHouseReportResult>> GetHouseListAsync(CongregationPlaceQueryDTO query);

        /// <summary>
        /// Reads one page of the works of the congregations of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works tab of the Congregation Report.
        /// Request Flow: ICongregationReportService.GetWorkListAsync() -> ICongregationReportRepository.GetWorkListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Works of the presences of the diocese; active filter.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 5.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationWorkReportResult>> GetWorkListAsync(CongregationPlaceQueryDTO query);

        /// <summary>
        /// Reads one page of the summary report in the scope of the signed-in Congregation portal account.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the Congregation portal.
        /// Request Flow: IPortalReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetPortalSummaryListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: One row per presence of the token's congregation (and province); a Local Superior: the house and its residents.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 1 with the token's congregation, province and house.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationSummaryResult>> GetPortalSummaryListAsync(CongregationSummaryQueryDTO query);

        /// <summary>
        /// Reads one page of the members away now or overdue in the scope of the signed-in Congregation portal account.
        /// </summary>
        /// <remarks>
        /// Purpose: The away members report of the Congregation portal.
        /// Request Flow: IPortalReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetPortalAwayMemberListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Open absences of the members in scope; a Local Superior: the residents of the house.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 2 with the token's congregation, province and house.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationAwayMemberResult>> GetPortalAwayMemberListAsync(CongregationAwayQueryDTO query);

        /// <summary>
        /// Reads one page of the temporary assignments ending or overdue in the scope of the signed-in Congregation portal account.
        /// </summary>
        /// <remarks>
        /// Purpose: The assignments ending report of the Congregation portal.
        /// Request Flow: IPortalReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetPortalAssignmentEndingListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Open temporary assignments of the members in scope; a Local Superior: the residents of the house.
        /// Repository Interaction: dbo.usp_CongregationReport_Get ActionId 3 with the token's congregation, province and house.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationAssignmentEndingResult>> GetPortalAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query);

        #endregion GET Methods
    }
}
