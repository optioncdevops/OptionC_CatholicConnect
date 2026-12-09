namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Parish
{
    /// <summary>
    /// Repository interface for the parishes of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Diocese.usp_Parish_Manage used by ParishService; every call is limited to the signed-in user's diocese.
    /// </summary>
    public interface IParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish list and the parish grid of a vicariate.
        /// Request Flow: IParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Paging, search, sort and the vicariate filter as given; the diocese is UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Five (get list): the page, then the total count.
        /// Response Details: A PagedResult of ParishBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishBaseResult>> GetParishListAsync(ParishQueryDTO query);

        /// <summary>
        /// Reads one parish of the diocese with its mission parishes, administrator and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form and the parish profile.
        /// Request Flow: IParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish of another diocese, or a mission parish, is not found; no password is read.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Four (get by id, three result sets since script 852).
        /// Response Details: The parish details, or null.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The parish details or null.</returns>
        Task<ParishDetailResult?> GetParishByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate, pastor, clergy, country and state lists and the code setting.
        /// Request Flow: IParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The pastor list holds only pastors who have no parish yet.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Six (form lists, six result sets).
        /// Response Details: The lists of the form.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        Task<ParishOptionsResult> GetParishOptionsAsync();

        /// <summary>
        /// Reads the stored logo file name of a parish of the signed-in user's diocese.
        /// </summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The file name row (its name is null when the parish has no logo), or null when the parish is not found.</returns>
        Task<ParishLogoFileResult?> GetLogoFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IParishService.AddParishAsync() -> IParishRepository.AddParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the duplicates, the vicariate, the state, the pastor and the clergy.
        /// Business Logic: Stamps CreatedBy with UserContextData.UserId; the clergy lists travel as JSON arrays of ids.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.One (insert, one transaction).
        /// Response Details: The new identifier (positive) or a negative ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new parish.</param>
        /// <param name="adminPassword">The administrator's password as typed; the procedure encrypts it (dbo.usp_Password_Encrypt).</param>
        /// <returns>The new identifier, or a negative status.</returns>
        Task<int> AddParishAsync(ParishDTO input, string adminPassword);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish of the diocese; its administrator account is kept as it is.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId and sends no administrator value: the procedure (script 492) keeps dbo.Parish.AdminUserId and the administrator's dbo.UserDetails row as they are.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Two (update, one transaction).
        /// Response Details: A ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<ParishSaveStatus> UpdateParishAsync(ParishUpdateDTO input);

        /// <summary>
        /// Sets the stored logo file name of a parish of the signed-in user's diocese.
        /// </summary>
        /// <param name="id">The parish identifier.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome with the replaced file to remove.</returns>
        Task<ParishLogoOutcomeResult> SetLogoFileNameAsync(int id, string fileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a parish of the diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId; refused while the parish has mission parishes.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Three (delete, one transaction).
        /// Response Details: ParishSaveStatus.Done, NotFound, HasFamilies, HasInstitutions, HasMissionParishes or InCluster (script 852).
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<ParishSaveStatus> DeleteParishAsync(int id);

        /// <summary>
        /// Clears the stored logo file name of a parish of the signed-in user's diocese.
        /// </summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome with the cleared file to remove.</returns>
        Task<ParishLogoOutcomeResult> ClearLogoFileNameAsync(int id);

        #endregion DELETE Methods
    }
}
