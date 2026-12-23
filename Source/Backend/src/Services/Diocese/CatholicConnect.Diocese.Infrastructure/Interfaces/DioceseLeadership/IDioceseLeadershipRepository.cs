namespace CatholicConnect.Diocese.Infrastructure.Interfaces.DioceseLeadership
{
    /// <summary>
    /// Repository interface for the leadership history of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_DioceseLeadership_Manage calls used by DioceseLeadershipService; every call is limited to UserContextData.DioceseId.
    /// </summary>
    public interface IDioceseLeadershipRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the whole leadership history of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the leadership history of the Diocese Details page.
        /// Request Flow: IDioceseLeadershipService.GetDioceseLeadershipAsync() -> IDioceseLeadershipRepository.GetDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId; the list is bounded (four offices), so it is returned whole.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryAsync.
        /// Response Details: The history rows, the current holder first within each office.
        /// </remarks>
        /// <returns>The history rows.</returns>
        Task<List<DioceseLeadershipResult>> GetDioceseLeadershipAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a past holder to the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the leadership history.
        /// Request Flow: IDioceseLeadershipService.AddDioceseLeadershipAsync() -> IDioceseLeadershipRepository.AddDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as the user.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.Two (add) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative DioceseLeadershipStatus.
        /// </remarks>
        /// <param name="input">The office and the values of the past holder.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        Task<int> AddDioceseLeadershipAsync(DioceseLeadershipDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a history row.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the leadership history.
        /// Request Flow: IDioceseLeadershipService.UpdateDioceseLeadershipAsync() -> IDioceseLeadershipRepository.UpdateDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as the user.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.Three (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A DioceseLeadershipStatus value.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<int> UpdateDioceseLeadershipAsync(DioceseLeadershipUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a past history row.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the leadership history.
        /// Request Flow: IDioceseLeadershipService.DeleteDioceseLeadershipAsync() -> IDioceseLeadershipRepository.DeleteDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as the user.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.Four (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A DioceseLeadershipStatus value.
        /// </remarks>
        /// <param name="id">The history row identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<int> DeleteDioceseLeadershipAsync(int id);

        #endregion DELETE Methods
    }
}
