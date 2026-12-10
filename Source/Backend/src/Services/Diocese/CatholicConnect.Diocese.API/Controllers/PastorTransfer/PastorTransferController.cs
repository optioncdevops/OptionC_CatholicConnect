namespace CatholicConnect.Diocese.API.Controllers.PastorTransfer
{
    /// <summary>
    /// API controller for the transfer of pastors, associate pastors and assistant pastors in the signed-in user's diocese in the Diocese microservice (menu feature "Transfer").
    /// Service Responsibility:
    /// - IPastorTransferService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Transfer)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PastorTransfer.ControllerDescription)]
    public class PastorTransferController(IPastorTransferService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's pastors, associate pastors and assistant pastors with the parish each serves.
        /// </summary>
        /// <remarks>
        /// Purpose: The transfer list (server-side paging, search, sort and the Type filter).
        /// Request Flow: Client API GET -> PastorTransferController.GetTransferPastors() -> IPastorTransferService.GetPastorListAsync() -> Database.
        /// Validation Details: PastorTransferQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPastorTransferService.GetPastorListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PastorTransferSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the Type filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetTransferPastors)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PastorTransfer.GetTransferPastorsSummary, Description = DioceseSwaggerOperationDocs.PastorTransfer.GetTransferPastorsDescription)]
        public async Task<IActionResult> GetTransferPastors([FromQuery] PastorTransferQueryDTO query)
        {
            return ApiResultArgs(await service.GetPastorListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the parishes a person may be transferred to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To list of the Parish type.
        /// Request Flow: Client API GET -> PastorTransferController.GetTransferParishes() -> IPastorTransferService.GetParishListAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPastorTransferService.GetParishListAsync().
        /// Response Details: Standard ResultArgs holding the list of PastorTransferParishResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The parishes of the diocese.</returns>
        /// <response code="200">The parishes.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetTransferParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PastorTransfer.GetTransferParishesSummary, Description = DioceseSwaggerOperationDocs.PastorTransfer.GetTransferParishesDescription)]
        public async Task<IActionResult> GetTransferParishes()
        {
            return ApiResultArgs(await service.GetParishListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the clusters a person may be posted to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer To lists when the Type of a row is "Cluster Parish".
        /// Request Flow: Client API GET -> PastorTransferController.GetTransferClusters() -> IPastorTransferService.GetClusterListAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPastorTransferService.GetClusterListAsync().
        /// Response Details: Standard ResultArgs holding the list of PastorTransferClusterResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The clusters of the diocese.</returns>
        /// <response code="200">The clusters.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetTransferClusters)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PastorTransfer.GetTransferClustersSummary, Description = DioceseSwaggerOperationDocs.PastorTransfer.GetTransferClustersDescription)]
        public async Task<IActionResult> GetTransferClusters()
        {
            return ApiResultArgs(await service.GetClusterListAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Transfers people between parishes, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer button of the page.
        /// Request Flow: Client API POST -> PastorTransferController.TransferPastors() -> IPastorTransferService.TransferPastorsAsync() -> Database.
        /// Validation Details: PastorTransferDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPastorTransferService.TransferPastorsAsync().
        /// Response Details: Standard ResultArgs holding the number of people moved with status 200, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The moves of the transfer.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Transferred, or no change to save.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another change collided with the transfer; nothing was saved.</response>
        /// <response code="422">A person or a parish is not valid; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.TransferPastors)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PastorTransfer.TransferPastorsSummary, Description = DioceseSwaggerOperationDocs.PastorTransfer.TransferPastorsDescription)]
        public async Task<IActionResult> TransferPastors([FromBody] PastorTransferDTO input)
        {
            return ApiResultArgs(await service.TransferPastorsAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
