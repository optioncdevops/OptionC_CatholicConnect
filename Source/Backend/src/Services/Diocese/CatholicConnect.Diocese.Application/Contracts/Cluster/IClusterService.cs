namespace CatholicConnect.Diocese.Application.Contracts.Cluster
{
    /// <summary>
    /// Service contract for the Cluster screens of the Diocese microservice (menu feature 11 "Cluster"): a cluster groups parishes of the diocese around a main parish.
    /// Service Responsibility:
    /// - Owns the business rules and the ResultArgs answers; every call is limited to the signed-in user's diocese.
    /// </summary>
    public interface IClusterService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's clusters.
        /// </summary>
        /// <remarks>
        /// Purpose: The cluster list.
        /// Request Flow: ClusterController.GetClusters() -> IClusterService.GetClusterListAsync() -> IClusterRepository.
        /// Validation Details: ClusterQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the parish filter on as given.
        /// Repository Interaction: Calls IClusterRepository.GetClusterListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetClusterListAsync(ClusterQueryDTO query);

        /// <summary>
        /// Returns one cluster of the diocese with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: The cluster edit form.
        /// Request Flow: ClusterController.GetCluster() -> IClusterService.GetClusterByIdAsync() -> IClusterRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: A cluster outside the diocese is not found.
        /// Repository Interaction: Calls IClusterRepository.GetClusterByIdAsync().
        /// Response Details: Success with the cluster; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>ResultArgs containing the cluster.</returns>
        Task<ResultArgs> GetClusterByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the cluster form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes and Main Parish lists and tell the form whether the Id is typed.
        /// Request Flow: ClusterController.GetClusterOptions() -> IClusterService.GetClusterOptionsAsync() -> IClusterRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: Empty lists are a normal answer.
        /// Repository Interaction: Calls IClusterRepository.GetClusterOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetClusterOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a cluster to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ClusterController.SaveCluster() -> IClusterService.AddClusterAsync() -> IClusterRepository.
        /// Validation Details: ClusterDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Notes are sanitised; the procedure checks the parishes, the main parish, the one-cluster-per-parish rule and the Id.
        /// Repository Interaction: Calls IClusterRepository.AddClusterAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new cluster.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddClusterAsync(ClusterDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a cluster of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ClusterController.UpdateCluster() -> IClusterService.UpdateClusterAsync() -> IClusterRepository.
        /// Validation Details: ClusterUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Notes are sanitised; the parishes of the cluster are replaced by the new list; the main parish stays while clergy serve the cluster.
        /// Repository Interaction: Calls IClusterRepository.UpdateClusterAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateClusterAsync(ClusterUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a cluster of the diocese (soft delete); its parishes are free again.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ClusterController.DeleteCluster() -> IClusterService.DeleteClusterAsync() -> IClusterRepository.
        /// Validation Details: The request must carry a user.
        /// Business Logic: Refused while clergy serve the cluster.
        /// Repository Interaction: Calls IClusterRepository.DeleteClusterAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteClusterAsync(int id);

        #endregion DELETE Methods
    }
}
