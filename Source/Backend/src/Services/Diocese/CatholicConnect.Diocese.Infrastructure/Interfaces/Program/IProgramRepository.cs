namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Program
{
    /// <summary>
    /// Repository interface for the Programs page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Program_Manage calls used by ProgramService; the diocese and the user come from UserContextData.
    /// </summary>
    public interface IProgramRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's programs.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program list.
        /// Request Flow: IProgramService.GetProgramListAsync() -> IProgramRepository.GetProgramListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ProgramSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ProgramSummaryResult>> GetProgramListAsync(ProgramQueryDTO query);

        /// <summary>
        /// Reads one program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program edit form.
        /// Request Flow: IProgramService.GetProgramByIdAsync() -> IProgramRepository.GetProgramByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a program of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The program, or null.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The program or null.</returns>
        Task<ProgramResult?> GetProgramByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IProgramService.AddProgramAsync() -> IProgramRepository.AddProgramAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the name.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -99 when the name exists.
        /// </remarks>
        /// <param name="input">The values of the new program.</param>
        /// <returns>The new id or a negative code.</returns>
        Task<int> AddProgramAsync(ProgramDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IProgramService.UpdateProgramAsync() -> IProgramRepository.UpdateProgramAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or NameExists.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        Task<ProgramSaveStatus> UpdateProgramAsync(ProgramUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program of the diocese (soft delete) unless it has live activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IProgramService.DeleteProgramAsync() -> IProgramRepository.DeleteProgramAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or HasActivities.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The outcome.</returns>
        Task<ProgramSaveStatus> DeleteProgramAsync(int id);

        #endregion DELETE Methods
    }
}
