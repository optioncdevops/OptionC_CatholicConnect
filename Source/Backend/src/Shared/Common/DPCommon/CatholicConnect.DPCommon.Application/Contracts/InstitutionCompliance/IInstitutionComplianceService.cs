namespace CatholicConnect.DPCommon.Application.Contracts.InstitutionCompliance
{
    /// <summary>
    /// Business logic of the Safe Environment Compliance report of the Diocese, Parish and Congregation portals (Institutions phase IN5).
    /// </summary>
    public interface IInstitutionComplianceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the report in the signed-in user's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReportAsync(InstitutionComplianceQueryDTO query);

        /// <summary>
        /// Returns the totals of the signed-in user's whole scope.
        /// </summary>
        /// <returns>ResultArgs containing the totals.</returns>
        Task<ResultArgs> GetSummaryAsync();

        #endregion GET Methods
    }
}
