namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff resources of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; reading needs the right on Prayer Content and
    /// saving or deleting needs Read/Write. Only the parish's own rows are listed and changed.
    /// Service Responsibility:
    /// - ICatholicResourceService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The resources service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CatholicResource.ControllerDescription)]
    public class CatholicResourceController(ICatholicResourceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of resources on the Prayer Content tab.
        /// Request Flow: Client API GET -> CatholicResourceController.GetCatholicResources() -> ICatholicResourceService.GetCatholicResourcesAsync() -> Database.
        /// Validation Details: CatholicResourceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICatholicResourceService.GetCatholicResourcesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatholicResources)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CatholicResource.GetCatholicResourcesSummary, Description = ParishSwaggerOperationDocs.CatholicResource.GetCatholicResourcesDescription)]
        public async Task<IActionResult> GetCatholicResources([FromQuery] CatholicResourceQueryDTO query)
        {
            return ApiResultArgs(await service.GetCatholicResourcesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: Client API POST -> CatholicResourceController.SaveCatholicResource() -> ICatholicResourceService.SaveCatholicResourceAsync() -> Database.
        /// Validation Details: CatholicResourceDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICatholicResourceService.SaveCatholicResourceAsync().
        /// Response Details: Standard ResultArgs with status 201 (added) or 200 (changed), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="409">The parish already has a row for that date and kind.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCatholicResource)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CatholicResource.SaveCatholicResourceSummary, Description = ParishSwaggerOperationDocs.CatholicResource.SaveCatholicResourceDescription)]
        public async Task<IActionResult> SaveCatholicResource([FromBody] CatholicResourceDTO input)
        {
            return ApiResultArgs(await service.SaveCatholicResourceAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads a PDF, PNG or JPEG file for one of the resources, replacing the file it had.
        /// </summary>
        /// <remarks>
        /// Purpose: The file upload of the Prayer Content resource form; members then see the file in a modal.
        /// Request Flow: Client API POST (multipart) -> CatholicResourceController.UploadCatholicResourceFile() -> ICatholicResourceService.UploadCatholicResourceFileAsync() -> File folder and Database.
        /// Validation Details: CatholicResourceFileDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICatholicResourceService.UploadCatholicResourceFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The resource and the file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Stored.</response>
        /// <response code="400">No file, a file over 10 MB, a name that is too long or an extension other than PDF, PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The resource is not one of the parish.</response>
        /// <response code="422">The file is not a PDF, PNG or JPEG file by its content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadCatholicResourceFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CatholicResource.UploadCatholicResourceFileSummary, Description = ParishSwaggerOperationDocs.CatholicResource.UploadCatholicResourceFileDescription)]
        public async Task<IActionResult> UploadCatholicResourceFile([FromForm] CatholicResourceFileDTO input)
        {
            return ApiResultArgs(await service.UploadCatholicResourceFileAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: Client API DELETE -> CatholicResourceController.DeleteCatholicResource() -> ICatholicResourceService.DeleteCatholicResourceAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICatholicResourceService.DeleteCatholicResourceAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCatholicResource)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CatholicResource.DeleteCatholicResourceSummary, Description = ParishSwaggerOperationDocs.CatholicResource.DeleteCatholicResourceDescription)]
        public async Task<IActionResult> DeleteCatholicResource([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCatholicResourceAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the uploaded file of one of the resources.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove-file action of the Prayer Content resource form.
        /// Request Flow: Client API DELETE -> CatholicResourceController.DeleteCatholicResourceFile() -> ICatholicResourceService.DeleteCatholicResourceFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICatholicResourceService.DeleteCatholicResourceFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The resource is not one of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCatholicResourceFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CatholicResource.DeleteCatholicResourceFileSummary, Description = ParishSwaggerOperationDocs.CatholicResource.DeleteCatholicResourceFileDescription)]
        public async Task<IActionResult> DeleteCatholicResourceFile([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCatholicResourceFileAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
