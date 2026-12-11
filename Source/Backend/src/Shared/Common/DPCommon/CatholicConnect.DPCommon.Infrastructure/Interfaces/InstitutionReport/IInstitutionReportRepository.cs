namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.InstitutionReport
{
    /// <summary>
    /// Repository contract of the Institutions report of the owner portals (Institutions phase IN4, dbo.usp_InstitutionReport_Get). The scope (diocese, parish with its missions, or
    /// congregation with its province or house) comes from UserContextData, never from the query.
    /// </summary>
    public interface IInstitutionReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the Institutions report in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions report page of the Diocese, Parish and Congregation portals.
        /// Request Flow: IInstitutionReportService.GetReportAsync() -> IInstitutionReportRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The filters as given; the scope of the token.
        /// Repository Interaction: dbo.usp_InstitutionReport_Get ActionId 1.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstitutionReportRowResult>> GetReportAsync(InstitutionReportQueryDTO query);

        /// <summary>
        /// Reads the counts of the Institutions card of the dashboard in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions card of the Diocese, Parish and Congregation dashboards.
        /// Request Flow: IInstitutionReportService.GetSummaryAsync() -> IInstitutionReportRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The whole scope of the token, no filter.
        /// Repository Interaction: dbo.usp_InstitutionReport_Get ActionId 2.
        /// Response Details: The counts and the types.
        /// </remarks>
        /// <returns>The counts and the types.</returns>
        Task<InstitutionReportSummaryResult> GetSummaryAsync();

        #endregion GET Methods
    }
}
