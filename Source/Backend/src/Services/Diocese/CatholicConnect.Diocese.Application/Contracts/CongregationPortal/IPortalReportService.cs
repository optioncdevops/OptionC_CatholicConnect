namespace CatholicConnect.Diocese.Application.Contracts.CongregationPortal
{
    /// <summary>
    /// Service contract of the reports of the Congregation portal (Religious Congregations RC9): the summary per diocese, the members away and overdue and the temporary assignments
    /// ending, in the scope of the signed-in account (congregation, province, Local Superior's house; decision RC17).
    /// </summary>
    public interface IPortalReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report in the token's scope (one row per diocese where the congregation is present).
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the portal.
        /// Request Flow: PortalReportController.GetSummary() -> IPortalReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetPortalSummaryListAsync().
        /// Validation Details: PortalSummaryQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: None beyond the account check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalSummaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSummaryListAsync(PortalSummaryQueryDTO query);

        /// <summary>
        /// Returns one page of the members away now or overdue in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The away members report of the portal.
        /// Request Flow: PortalReportController.GetAwayMembers() -> IPortalReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetPortalAwayMemberListAsync().
        /// Validation Details: PortalAwayQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: None beyond the account check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalAwayMemberListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAwayMemberListAsync(PortalAwayQueryDTO query);

        /// <summary>
        /// Returns one page of the temporary assignments ending or overdue in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The assignments ending report of the portal.
        /// Request Flow: PortalReportController.GetAssignmentsEnding() -> IPortalReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetPortalAssignmentEndingListAsync().
        /// Validation Details: PortalAssignmentEndingQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: None beyond the account check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetPortalAssignmentEndingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAssignmentEndingListAsync(PortalAssignmentEndingQueryDTO query);

        #endregion GET Methods
    }
}
