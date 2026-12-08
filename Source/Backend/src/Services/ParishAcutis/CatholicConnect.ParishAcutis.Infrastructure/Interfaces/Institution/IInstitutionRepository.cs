namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Institution
{
    /// <summary>
    /// Repository interface of the platform admin's read-only view of the institution register across every diocese (Institutions phase IN4).
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_Institution_Get calls (list, get, options, summary) used by InstitutionService; only Result DTOs leave this layer.
    /// </summary>
    public interface IInstitutionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institutions of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions list of the Acutis portal.
        /// Request Flow: IInstitutionService.GetInstitutionListAsync() -> IInstitutionRepository.GetInstitutionListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the diocese, owner kind, type and status filters as given (no diocese = every diocese); page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of InstitutionListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstitutionListResult>> GetInstitutionListAsync(InstitutionQueryDTO query);

        /// <summary>
        /// Reads one institution and its open supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only details page.
        /// Request Flow: IInstitutionService.GetInstitutionByIdAsync() -> IInstitutionRepository.GetInstitutionByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No diocese scope (the platform admin reads every diocese); an unknown or deleted institution gives null.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The institution and its supporting parishes, or null.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The details or null.</returns>
        Task<InstitutionViewResult?> GetInstitutionByIdAsync(int id);

        /// <summary>
        /// Reads the filter choices of the list: dioceses, institution types, owner kinds.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the filters of the Institutions list.
        /// Request Flow: IInstitutionService.GetInstitutionOptionsAsync() -> IInstitutionRepository.GetInstitutionOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live dioceses, the active types, the four owner kinds.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InstitutionOptionsResult.
        /// </remarks>
        /// <returns>The filter choices.</returns>
        Task<InstitutionOptionsResult> GetInstitutionOptionsAsync();

        /// <summary>
        /// Reads the dashboard figures of the register across every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions card of the Acutis dashboard.
        /// Request Flow: IInstitutionService.GetInstitutionSummaryAsync() -> IInstitutionRepository.GetInstitutionSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Totals, the count per owner kind and the InstitutionLimits.SummaryTopDioceseCount dioceses with the most institutions.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.Four (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InstitutionSummaryResult.
        /// </remarks>
        /// <returns>The dashboard figures.</returns>
        Task<InstitutionSummaryResult> GetInstitutionSummaryAsync();

        #endregion GET Methods
    }
}
