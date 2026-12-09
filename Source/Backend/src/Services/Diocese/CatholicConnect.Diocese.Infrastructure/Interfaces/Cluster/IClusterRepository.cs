namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Cluster
{
    /// <summary>
    /// Repository interface for the Cluster screens of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Cluster_Manage calls used by ClusterService; every call is limited to UserContextData.DioceseId.
    /// </summary>
    public interface IClusterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's clusters.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the cluster list.
        /// Request Flow: IClusterService.GetClusterListAsync() -> IClusterRepository.GetClusterListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the parish filter as given; reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ClusterSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ClusterSummaryResult>> GetClusterListAsync(ClusterQueryDTO query);

        /// <summary>
        /// Reads one cluster of the diocese with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the cluster edit form.
        /// Request Flow: IClusterService.GetClusterByIdAsync() -> IClusterRepository.GetClusterByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a cluster of another diocese is not found; three result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The cluster, or null.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>The cluster or null.</returns>
        Task<ClusterResult?> GetClusterByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the cluster form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes and Main Parish lists and the Id setting.
        /// Request Flow: IClusterService.GetClusterOptionsAsync() -> IClusterRepository.GetClusterOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Six (form lists) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists of the form.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        Task<ClusterOptionsResult> GetClusterOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a cluster to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IClusterService.AddClusterAsync() -> IClusterRepository.AddClusterAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese, the parishes as one JSON array and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: the new identifier or a negative ClusterSaveStatus, and the parish a code -4 is about.
        /// </remarks>
        /// <param name="input">The values of the new cluster.</param>
        /// <returns>The outcome of the add.</returns>
        Task<ClusterSaveOutcomeResult> AddClusterAsync(ClusterDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a cluster of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IClusterService.UpdateClusterAsync() -> IClusterRepository.UpdateClusterAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese, the parishes as one JSON array and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome row: 1, 0 or a negative ClusterSaveStatus, and the parish a code -4 is about.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        Task<ClusterSaveOutcomeResult> UpdateClusterAsync(ClusterUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a cluster of the diocese; its parishes are free again.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IClusterService.DeleteClusterAsync() -> IClusterRepository.DeleteClusterAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ClusterManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: ClusterSaveStatus.Done, NotFound or HasClergy.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<ClusterSaveStatus> DeleteClusterAsync(int id);

        #endregion DELETE Methods
    }
}
