namespace CatholicConnect.Diocese.Application.Contracts.CongregationReport
{
    /// <summary>
    /// Service contract of the Congregation Report of the Diocese microservice (Religious Congregations RC9, menu "Reports" > "Congregation Report", feature 37): the summary per
    /// congregation, the members away and overdue, the temporary assignments ending, the houses and the works of the congregations present in the signed-in user's diocese. Every
    /// report is a paged read; the diocese comes from the token.
    /// </summary>
    public interface ICongregationReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the summary report (one row per congregation present in the diocese).
        /// </summary>
        /// <remarks>
        /// Purpose: The Summary tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetSummary() -> ICongregationReportService.GetSummaryListAsync() -> ICongregationReportRepository.GetSummaryListAsync().
        /// Validation Details: CongregationSummaryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetSummaryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetSummaryListAsync(CongregationSummaryQueryDTO query);

        /// <summary>
        /// Returns one page of the members away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away &amp; Overdue tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetAwayMembers() -> ICongregationReportService.GetAwayMemberListAsync() -> ICongregationReportRepository.GetAwayMemberListAsync().
        /// Validation Details: CongregationAwayQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetAwayMemberListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAwayMemberListAsync(CongregationAwayQueryDTO query);

        /// <summary>
        /// Returns one page of the temporary assignments ending within the window or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments Ending tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetAssignmentsEnding() -> ICongregationReportService.GetAssignmentEndingListAsync() -> ICongregationReportRepository.GetAssignmentEndingListAsync().
        /// Validation Details: CongregationAssignmentEndingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetAssignmentEndingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query);

        /// <summary>
        /// Returns one page of the houses of the congregations present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetHouses() -> ICongregationReportService.GetHouseListAsync() -> ICongregationReportRepository.GetHouseListAsync().
        /// Validation Details: CongregationPlaceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetHouseListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetHouseListAsync(CongregationPlaceQueryDTO query);

        /// <summary>
        /// Returns one page of the works of the congregations present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works tab of the Congregation Report.
        /// Request Flow: CongregationReportController.GetWorks() -> ICongregationReportService.GetWorkListAsync() -> ICongregationReportRepository.GetWorkListAsync().
        /// Validation Details: CongregationPlaceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None beyond the user check.
        /// Repository Interaction: Calls ICongregationReportRepository.GetWorkListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetWorkListAsync(CongregationPlaceQueryDTO query);

        #endregion GET Methods
    }
}
