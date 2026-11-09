namespace CatholicConnect.Diocese.Infrastructure.Interfaces.MissionParish
{
    /// <summary>
    /// Repository interface for the mission parishes of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Diocese.usp_MissionParish_Manage used by MissionParishService; every call is limited to the signed-in user's diocese.
    /// </summary>
    public interface IMissionParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the mission parish list.
        /// Request Flow: IMissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.GetMissionParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Paging, search, sort and the parish filter as given; the diocese is UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Five (get list): the page, then the total count.
        /// Response Details: A PagedResult of MissionParishBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MissionParishBaseResult>> GetMissionParishListAsync(MissionParishQueryDTO query);

        /// <summary>
        /// Reads one mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the mission parish edit form.
        /// Request Flow: IMissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.GetMissionParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A mission parish of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Four (get by id).
        /// Response Details: The mission parish, or null.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The mission parish or null.</returns>
        Task<MissionParishResult?> GetMissionParishByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the mission parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish, country and state lists and the code setting.
        /// Request Flow: IMissionParishService.GetMissionParishOptionsAsync() -> IMissionParishRepository.GetMissionParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Six (form lists, four result sets).
        /// Response Details: The lists of the form.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        Task<MissionParishOptionsResult> GetMissionParishOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMissionParishService.AddMissionParishAsync() -> IMissionParishRepository.AddMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the duplicates, the main parish and the state.
        /// Business Logic: Stamps CreatedBy with UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.One (insert).
        /// Response Details: The new identifier (positive) or a negative ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new mission parish.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        Task<int> AddMissionParishAsync(MissionParishDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.UpdateMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Two (update).
        /// Response Details: A ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<ParishSaveStatus> UpdateMissionParishAsync(MissionParishUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IMissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.DeleteMissionParishAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Three (delete).
        /// Response Details: ParishSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<ParishSaveStatus> DeleteMissionParishAsync(int id);

        #endregion DELETE Methods
    }
}
