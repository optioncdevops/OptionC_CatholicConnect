namespace CatholicConnect.ParishAcutis.Application.Contracts.Institution
{
    /// <summary>
    /// Service contract of the platform admin's read-only view of the institution register across every diocese (menu "Institutions", Institutions phase IN4).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Institutions list, the read-only details page, the list filters and the dashboard card; nothing is written.
    /// </summary>
    public interface IInstitutionService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions list (name order by default; diocese, owner kind, type and status filters).
        /// Request Flow: InstitutionController.GetInstitutions() -> IInstitutionService.GetInstitutionListAsync() -> IInstitutionRepository.GetInstitutionListAsync().
        /// Validation Details: InstitutionQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInstitutionListAsync(InstitutionQueryDTO query);

        /// <summary>
        /// Returns one institution, read only, with its supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only details page.
        /// Request Flow: InstitutionController.GetInstitution() -> IInstitutionService.GetInstitutionByIdAsync() -> IInstitutionRepository.GetInstitutionByIdAsync().
        /// Validation Details: The request must carry a user; the id must be positive.
        /// Business Logic: An unknown institution answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs containing the details.</returns>
        Task<ResultArgs> GetInstitutionByIdAsync(int id);

        /// <summary>
        /// Returns the filter choices of the list: dioceses, institution types, owner kinds.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the filters of the Institutions list.
        /// Request Flow: InstitutionController.GetInstitutionOptions() -> IInstitutionService.GetInstitutionOptionsAsync() -> IInstitutionRepository.GetInstitutionOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the filter choices.</returns>
        Task<ResultArgs> GetInstitutionOptionsAsync();

        /// <summary>
        /// Returns the dashboard figures of the register across every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions card of the Acutis dashboard.
        /// Request Flow: InstitutionController.GetInstitutionSummary() -> IInstitutionService.GetInstitutionSummaryAsync() -> IInstitutionRepository.GetInstitutionSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IInstitutionRepository.GetInstitutionSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the totals, the count per owner kind and the top dioceses.</returns>
        Task<ResultArgs> GetInstitutionSummaryAsync();

        #endregion GET Methods
    }
}
