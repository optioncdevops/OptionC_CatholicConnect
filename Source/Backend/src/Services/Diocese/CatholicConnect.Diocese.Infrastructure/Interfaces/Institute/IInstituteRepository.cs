namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Institute
{
    /// <summary>
    /// Repository interface for the institutes of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Institute_Manage calls used by InstituteService; every call is limited to UserContextData.DioceseId.
    /// </summary>
    public interface IInstituteRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's institutes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute list.
        /// Request Flow: IInstituteService.GetInstituteListAsync() -> IInstituteRepository.GetInstituteListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of InstituteSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstituteSummaryResult>> GetInstituteListAsync(InstituteQueryDTO query);

        /// <summary>
        /// Reads one institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute edit form.
        /// Request Flow: IInstituteService.GetInstituteByIdAsync() -> IInstituteRepository.GetInstituteByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so an institute of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The institute, or null.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>The institute or null.</returns>
        Task<InstituteResult?> GetInstituteByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institute to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IInstituteService.AddInstituteAsync() -> IInstituteRepository.AddInstituteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative InstituteSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new institute.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        Task<int> AddInstituteAsync(InstituteDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IInstituteService.UpdateInstituteAsync() -> IInstituteRepository.UpdateInstituteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: An InstituteSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<InstituteSaveStatus> UpdateInstituteAsync(InstituteUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IInstituteService.DeleteInstituteAsync() -> IInstituteRepository.DeleteInstituteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: InstituteSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<InstituteSaveStatus> DeleteInstituteAsync(int id);

        #endregion DELETE Methods
    }
}
