namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Congregation
{
    /// <summary>
    /// Repository interface for the congregation master of the ParishAcutis microservice (Religious Congregations, decision RC2).
    /// Repository Responsibility:
    /// - Declares the dbo.usp_Congregation_Manage calls used by CongregationService; only Result DTOs leave this layer and the stored logo file name is never
    ///   part of a result returned to the client.
    /// </summary>
    public interface ICongregationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the congregation master.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregations list.
        /// Request Flow: ICongregationService.GetCongregationListAsync() -> ICongregationRepository.GetCongregationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the type, right and active filters as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationListResult>> GetCongregationListAsync(CongregationQueryDTO query);

        /// <summary>
        /// Reads one congregation with the names of its home diocese and generalate country and its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the congregation form.
        /// Request Flow: ICongregationService.GetCongregationByIdAsync() -> ICongregationRepository.GetCongregationByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted congregation is not found; the stored logo file name is not mapped.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The congregation, or null.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The congregation or null.</returns>
        Task<CongregationResult?> GetCongregationByIdAsync(int id);

        /// <summary>
        /// Reads the matching active congregations and the live dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Link To Existing picker and the home diocese select.
        /// Request Flow: ICongregationService.GetCongregationOptionsAsync() -> ICongregationRepository.GetCongregationOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: At most PageSize congregations whose name or abbreviation starts with the search text, of the type when one is given; the dioceses whole (bounded).
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The congregations and the dioceses.
        /// </remarks>
        /// <param name="query">The type, the search text and the page size.</param>
        /// <returns>The two lists.</returns>
        Task<CongregationOptionsResult> GetCongregationOptionsAsync(CongregationOptionQueryDTO query);

        /// <summary>
        /// Reads the stored logo file name of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the logo file to hand out.
        /// Request Flow: ICongregationService.GetCongregationLogoAsync() -> ICongregationRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted congregation and a congregation without a logo give null.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync, mapping only LogoFileName.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The file name or null.</returns>
        Task<string?> GetLogoFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation to the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ICongregationService.AddCongregationAsync() -> ICongregationRepository.AddCongregationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure checks the name in the type, the home diocese and the country.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative CongregationSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new congregation.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<CongregationSaveResult> AddCongregationAsync(CongregationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ICongregationService.UpdateCongregationAsync() -> ICongregationRepository.UpdateCongregationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses a type change while the congregation is present in a diocese.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CongregationSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        Task<CongregationSaveResult> UpdateCongregationAsync(CongregationUpdateDTO input);

        /// <summary>
        /// Records a new logo file for a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload.
        /// Request Flow: ICongregationService.SaveCongregationLogoAsync() -> ICongregationRepository.SetLogoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure answers the file it replaces.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Seven (set logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Done or NotFound, and the replaced file name.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <param name="logoFileName">The server-chosen name of the stored file.</param>
        /// <returns>The outcome of the change.</returns>
        Task<CongregationSaveResult> SetLogoAsync(int id, string logoFileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ICongregationService.DeleteCongregationAsync() -> ICongregationRepository.DeleteCongregationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while a diocese or a province uses the congregation.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CongregationSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<CongregationSaveResult> DeleteCongregationAsync(int id);

        /// <summary>
        /// Clears the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo removal.
        /// Request Flow: ICongregationService.DeleteCongregationLogoAsync() -> ICongregationRepository.ClearLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; a congregation without a logo gives NotFound.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Eight (clear logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Done or NotFound, and the file to remove.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The outcome of the change.</returns>
        Task<CongregationSaveResult> ClearLogoAsync(int id);

        #endregion DELETE Methods
    }
}
