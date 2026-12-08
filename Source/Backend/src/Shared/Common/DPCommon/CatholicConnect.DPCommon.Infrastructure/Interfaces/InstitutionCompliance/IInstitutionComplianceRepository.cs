namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.InstitutionCompliance
{
    /// <summary>
    /// Data access of the Safe Environment Compliance report of the owner portals (Institutions phase IN5): dbo.usp_InstitutionCompliance_Get (script 750). The scope comes from
    /// UserContextData (the token).
    /// </summary>
    public interface IInstitutionComplianceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the report (ActionId 1).
        /// </summary>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<InstitutionComplianceRowResult>> GetReportAsync(InstitutionComplianceQueryDTO query);

        /// <summary>
        /// Reads the totals of the caller's whole scope (ActionId 2).
        /// </summary>
        /// <returns>The totals.</returns>
        Task<InstitutionComplianceSummaryResult> GetSummaryAsync();

        #endregion GET Methods
    }
}
