namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the Catholic resources of the Parish microservice (Prayer page, feature 131). Every signed-in parish user with the right reads the links of the Church
    /// and the items of the parish.
    /// Service Responsibility:
    /// - IResourceService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The resource service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Resource.ControllerDescription)]
    public class ResourceController(IResourceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the resource links and the items of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Catholic Resources tab.
        /// Request Flow: Client API GET -> ResourceController.GetResources() -> IResourceService.GetResourcesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IResourceService.GetResourcesAsync().
        /// Response Details: Standard ResultArgs holding a ResourcesResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The links and the parish items.</returns>
        /// <response code="200">The resources.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetResources)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Resource.GetResourcesSummary, Description = ParishSwaggerOperationDocs.Resource.GetResourcesDescription)]
        public async Task<IActionResult> GetResources()
        {
            return ApiResultArgs(await service.GetResourcesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the uploaded file of one resource of the parish, served inline.
        /// </summary>
        /// <remarks>
        /// Purpose: The file modal of a resource on the Catholic Resources tab; the browser never receives a file path.
        /// Request Flow: Client API GET -> ResourceController.GetResourceFile() -> IResourceService.GetResourceFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IResourceService.GetResourceFileAsync().
        /// Response Details: The file (application/pdf, image/png or image/jpeg, no attachment name) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">No such resource of the parish, it has no file, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetResourceFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Resource.GetResourceFileSummary, Description = ParishSwaggerOperationDocs.Resource.GetResourceFileDescription)]
        public async Task<IActionResult> GetResourceFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetResourceFileAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
