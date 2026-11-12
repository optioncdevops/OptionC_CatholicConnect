namespace CatholicConnect.Parish.Infrastructure.Interfaces.MissionParish
{
    /// <summary>
    /// Repository interface for the Mission Parishes screens of the Parish microservice.
    /// Repository Responsibility:
    /// - Declares the Parish.usp_MissionParish_Manage calls used by MissionParishService; the main parish is always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface IMissionParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the mission parishes of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid.
        /// Request Flow: IMissionParishService.GetMissionParishListAsync() -> IMissionParishRepository.GetMissionParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MissionParishBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MissionParishBaseResult>> GetMissionParishListAsync(MissionParishQueryDTO query);

        /// <summary>
        /// Reads one mission parish of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IMissionParishService.GetMissionParishByIdAsync() -> IMissionParishRepository.GetMissionParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A mission parish of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The mission parish, or null.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The mission parish or null.</returns>
        Task<MissionParishResult?> GetMissionParishByIdAsync(int id);

        /// <summary>
        /// Reads the lists and the code setting of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects and decide whether the Id field is shown.
        /// Request Flow: IMissionParishService.GetOptionsAsync() -> IMissionParishRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries with HasStates, the active states, the diocese's code setting and the main parish's country and state.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists and the setting.</returns>
        Task<MissionParishOptionsResult> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMissionParishService.AddMissionParishAsync() -> IMissionParishRepository.AddMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure generates or checks the code, checks the state and the e-mail and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MissionParishSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<MissionParishSaveResult> AddMissionParishAsync(MissionParishDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMissionParishService.UpdateMissionParishAsync() -> IMissionParishRepository.UpdateMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the state and the e-mail; the code never changes.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MissionParishSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        Task<MissionParishSaveResult> UpdateMissionParishAsync(MissionParishUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a mission parish of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IMissionParishService.DeleteMissionParishAsync() -> IMissionParishRepository.DeleteMissionParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a mission parish of another parish and one with users attached.
        /// Repository Interaction: Runs StoredProcedure.MissionParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MissionParishSaveStatus.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<MissionParishSaveResult> DeleteMissionParishAsync(int id);

        #endregion DELETE Methods
    }
}
