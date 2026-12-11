namespace CatholicConnect.DPCommon.Application.Contracts.InstitutionReport
{
    /// <summary>
    /// Business logic of the Institutions report and the Institutions dashboard card of the owner portals (Diocese, Parish and Congregation services, Institutions phase IN4).
    /// The scope and the user come from the token.
    /// </summary>
    public interface IInstitutionReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Institutions report in the signed-in user's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing a PagedResult of InstitutionReportRowResult.</returns>
        Task<ResultArgs> GetReportAsync(InstitutionReportQueryDTO query);

        /// <summary>
        /// Returns the counts of the Institutions card of the dashboard in the signed-in user's scope.
        /// </summary>
        /// <returns>ResultArgs containing an InstitutionReportSummaryResult.</returns>
        Task<ResultArgs> GetSummaryAsync();

        /// <summary>
        /// Returns the filter lists of the Institutions report (the types and the parishes) in the signed-in user's scope.
        /// </summary>
        /// <returns>ResultArgs containing an InstitutionReportOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync();

        #endregion GET Methods
    }
}
