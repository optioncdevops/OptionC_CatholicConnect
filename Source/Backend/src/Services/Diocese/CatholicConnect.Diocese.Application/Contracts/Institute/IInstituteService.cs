namespace CatholicConnect.Diocese.Application.Contracts.Institute
{
    /// <summary>
    /// Service contract for the institutes of the signed-in user's diocese.
    /// Acts as the business-logic layer between InstituteController and IInstituteRepository.
    /// </summary>
    public interface IInstituteService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's institutes.
        /// </summary>
        /// <remarks>
        /// Purpose: The institute list (paged, sorted and searched on the server).
        /// Request Flow: InstituteController.GetInstitutes() -> IInstituteService.GetInstituteListAsync() -> IInstituteRepository.GetInstituteListAsync().
        /// Validation Details: InstituteQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IInstituteRepository.GetInstituteListAsync().
        /// Response Details: ResultArgs with a PagedResult of InstituteSummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInstituteListAsync(InstituteQueryDTO query);

        /// <summary>
        /// Returns one institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute edit form.
        /// Request Flow: InstituteController.GetInstitute() -> IInstituteService.GetInstituteByIdAsync() -> IInstituteRepository.GetInstituteByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An institute of another diocese, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls IInstituteRepository.GetInstituteByIdAsync().
        /// Response Details: ResultArgs with an InstituteResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>ResultArgs containing the institute.</returns>
        Task<ResultArgs> GetInstituteByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institute to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: InstituteController.SaveInstitute() -> IInstituteService.AddInstituteAsync() -> IInstituteRepository.AddInstituteAsync().
        /// Validation Details: InstituteDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A duplicate code or name is Conflict with its message.
        /// Repository Interaction: Calls IInstituteRepository.AddInstituteAsync().
        /// Response Details: ResultArgs with Created and the new id, UnAuthorized, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new institute.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddInstituteAsync(InstituteDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: InstituteController.UpdateInstitute() -> IInstituteService.UpdateInstituteAsync() -> IInstituteRepository.UpdateInstituteAsync().
        /// Validation Details: InstituteUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As the add, plus NotFound for an institute outside the diocese.
        /// Repository Interaction: Calls IInstituteRepository.UpdateInstituteAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound, Conflict or InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateInstituteAsync(InstituteUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institute of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: InstituteController.DeleteInstitute() -> IInstituteService.DeleteInstituteAsync() -> IInstituteRepository.DeleteInstituteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An institute outside the diocese answers NotFound.
        /// Repository Interaction: Calls IInstituteRepository.DeleteInstituteAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteInstituteAsync(int id);

        #endregion DELETE Methods
    }
}
