namespace CatholicConnect.Diocese.API.Controllers.Cluster
{
    /// <summary>
    /// API controller for the clusters of the signed-in user's diocese in the Diocese microservice (menu feature 11 "Cluster"): a cluster groups parishes around a main parish.
    /// Service Responsibility:
    /// - IClusterService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Cluster)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Cluster.ControllerDescription)]
    public class ClusterController(IClusterService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's clusters.
        /// </summary>
        /// <remarks>
        /// Purpose: The cluster list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> ClusterController.GetClusters() -> IClusterService.GetClusterListAsync() -> Database.
        /// Validation Details: ClusterQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterService.GetClusterListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ClusterSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetClusters)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Cluster.GetClustersSummary, Description = DioceseSwaggerOperationDocs.Cluster.GetClustersDescription)]
        public async Task<IActionResult> GetClusters([FromQuery] ClusterQueryDTO query)
        {
            return ApiResultArgs(await service.GetClusterListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one cluster of the diocese with its parishes and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the cluster edit form.
        /// Request Flow: Client API GET -> ClusterController.GetCluster() -> IClusterService.GetClusterByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterService.GetClusterByIdAsync().
        /// Response Details: Standard ResultArgs holding a ClusterResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>The cluster.</returns>
        /// <response code="200">The cluster.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such cluster in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCluster)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Cluster.GetClusterSummary, Description = DioceseSwaggerOperationDocs.Cluster.GetClusterDescription)]
        public async Task<IActionResult> GetCluster([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetClusterByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the cluster form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes and Main Parish lists and tell the form whether the Id is typed.
        /// Request Flow: Client API GET -> ClusterController.GetClusterOptions() -> IClusterService.GetClusterOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterService.GetClusterOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ClusterOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetClusterOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Cluster.GetClusterOptionsSummary, Description = DioceseSwaggerOperationDocs.Cluster.GetClusterOptionsDescription)]
        public async Task<IActionResult> GetClusterOptions()
        {
            return ApiResultArgs(await service.GetClusterOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a cluster to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> ClusterController.SaveCluster() -> IClusterService.AddClusterAsync() -> Database.
        /// Validation Details: ClusterDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterService.AddClusterAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new cluster.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The Id is already used, or a parish is already in another cluster.</response>
        /// <response code="422">The Id is missing, a parish is not valid, or the main parish is not one of the parishes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveCluster)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Cluster.SaveClusterSummary, Description = DioceseSwaggerOperationDocs.Cluster.SaveClusterDescription)]
        public async Task<IActionResult> SaveCluster([FromBody] ClusterDTO input)
        {
            return ApiResultArgs(await service.AddClusterAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a cluster of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> ClusterController.UpdateCluster() -> IClusterService.UpdateClusterAsync() -> Database.
        /// Validation Details: ClusterUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterService.UpdateClusterAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such cluster in the diocese.</response>
        /// <response code="409">A parish is already in another cluster, or the main parish is locked while clergy serve the cluster.</response>
        /// <response code="422">A parish is not valid, or the main parish is not one of the parishes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCluster)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Cluster.UpdateClusterSummary, Description = DioceseSwaggerOperationDocs.Cluster.UpdateClusterDescription)]
        public async Task<IActionResult> UpdateCluster([FromBody] ClusterUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateClusterAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a cluster of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> ClusterController.DeleteCluster() -> IClusterService.DeleteClusterAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IClusterService.DeleteClusterAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The cluster identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such cluster in the diocese.</response>
        /// <response code="409">Clergy serve the cluster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCluster)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Cluster.DeleteClusterSummary, Description = DioceseSwaggerOperationDocs.Cluster.DeleteClusterDescription)]
        public async Task<IActionResult> DeleteCluster([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteClusterAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
