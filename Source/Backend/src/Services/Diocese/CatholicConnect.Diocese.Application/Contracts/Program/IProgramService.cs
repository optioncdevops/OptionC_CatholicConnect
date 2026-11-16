namespace CatholicConnect.Diocese.Application.Contracts.Program
{
    /// <summary>
    /// Service contract for the programs of the signed-in user's diocese.
    /// Acts as the business-logic layer between ProgramController and IProgramRepository.
    /// </summary>
    public interface IProgramService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's programs.
        /// </summary>
        /// <remarks>
        /// Purpose: The program list (paged, sorted and searched on the server).
        /// Request Flow: ProgramController.GetPrograms() -> IProgramService.GetProgramListAsync() -> IProgramRepository.GetProgramListAsync().
        /// Validation Details: ProgramQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IProgramRepository.GetProgramListAsync().
        /// Response Details: ResultArgs with a PagedResult of ProgramSummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetProgramListAsync(ProgramQueryDTO query);

        /// <summary>
        /// Returns one program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program edit form.
        /// Request Flow: ProgramController.GetProgram() -> IProgramService.GetProgramByIdAsync() -> IProgramRepository.GetProgramByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A program of another diocese, or a deleted one, answers NotFound.
        /// Repository Interaction: Calls IProgramRepository.GetProgramByIdAsync().
        /// Response Details: ResultArgs with a ProgramResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs containing the program.</returns>
        Task<ResultArgs> GetProgramByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ProgramController.SaveProgram() -> IProgramService.AddProgramAsync() -> IProgramRepository.AddProgramAsync().
        /// Validation Details: ProgramDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a duplicate name is Conflict.
        /// Repository Interaction: Calls IProgramRepository.AddProgramAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new program.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddProgramAsync(ProgramDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ProgramController.UpdateProgram() -> IProgramService.UpdateProgramAsync() -> IProgramRepository.UpdateProgramAsync().
        /// Validation Details: ProgramUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate name is Conflict.
        /// Repository Interaction: Calls IProgramRepository.UpdateProgramAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateProgramAsync(ProgramUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program of the diocese (soft delete) unless it has live activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ProgramController.DeleteProgram() -> IProgramService.DeleteProgramAsync() -> IProgramRepository.DeleteProgramAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; live activities answer Conflict.
        /// Repository Interaction: Calls IProgramRepository.DeleteProgramAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteProgramAsync(int id);

        #endregion DELETE Methods
    }
}
