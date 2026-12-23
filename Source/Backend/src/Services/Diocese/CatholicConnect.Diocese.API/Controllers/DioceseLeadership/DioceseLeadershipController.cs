namespace CatholicConnect.Diocese.API.Controllers.DioceseLeadership
{
    /// <summary>
    /// API controller for the leadership history (Bishop, Bishop's Secretary, Vicar General, Administrator) of the signed-in user's diocese in the Diocese microservice
    /// (menu feature "Diocese", the same right as the Diocese Details page). The diocese is always the one in the user's token; no action takes a diocese id.
    /// Service Responsibility:
    /// - IDioceseLeadershipService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Diocese)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.DioceseLeadership.ControllerDescription)]
    public class DioceseLeadershipController(IDioceseLeadershipService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the leadership history of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the leadership history of the Diocese Details page.
        /// Request Flow: Client API GET -> DioceseLeadershipController.GetDioceseLeadership() -> IDioceseLeadershipService.GetDioceseLeadershipAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read Only or Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseLeadershipService.GetDioceseLeadershipAsync().
        /// Response Details: Standard ResultArgs holding a list of DioceseLeadershipResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The history rows.</returns>
        /// <response code="200">The history rows.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetDioceseLeadership)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseLeadership.GetDioceseLeadershipSummary, Description = DioceseSwaggerOperationDocs.DioceseLeadership.GetDioceseLeadershipDescription)]
        public async Task<IActionResult> GetDioceseLeadership()
        {
            return ApiResultArgs(await service.GetDioceseLeadershipAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a past holder of an office to the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form of the leadership history.
        /// Request Flow: Client API POST -> DioceseLeadershipController.SaveDioceseLeadership() -> IDioceseLeadershipService.AddDioceseLeadershipAsync() -> Database.
        /// Validation Details: DioceseLeadershipDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseLeadershipService.AddDioceseLeadershipAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The office and the values of the past holder.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The period overlaps another holder of the same office.</response>
        /// <response code="422">The end date is before the start date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveDioceseLeadership)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseLeadership.SaveDioceseLeadershipSummary, Description = DioceseSwaggerOperationDocs.DioceseLeadership.SaveDioceseLeadershipDescription)]
        public async Task<IActionResult> SaveDioceseLeadership([FromBody] DioceseLeadershipDTO input)
        {
            return ApiResultArgs(await service.AddDioceseLeadershipAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a row of the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form of the leadership history.
        /// Request Flow: Client API PUT -> DioceseLeadershipController.UpdateDioceseLeadership() -> IDioceseLeadershipService.UpdateDioceseLeadershipAsync() -> Database.
        /// Validation Details: DioceseLeadershipUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseLeadershipService.UpdateDioceseLeadershipAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such history row in the diocese.</response>
        /// <response code="409">The period overlaps another holder of the same office.</response>
        /// <response code="422">The dates do not fit, or the current holder was given an end date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateDioceseLeadership)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseLeadership.UpdateDioceseLeadershipSummary, Description = DioceseSwaggerOperationDocs.DioceseLeadership.UpdateDioceseLeadershipDescription)]
        public async Task<IActionResult> UpdateDioceseLeadership([FromBody] DioceseLeadershipUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateDioceseLeadershipAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a past holder from the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the leadership history.
        /// Request Flow: Client API DELETE -> DioceseLeadershipController.DeleteDioceseLeadership() -> IDioceseLeadershipService.DeleteDioceseLeadershipAsync() -> Database.
        /// Validation Details: DioceseLeadershipKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseLeadershipService.DeleteDioceseLeadershipAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="key">The history row identifier (query string id).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such history row in the diocese.</response>
        /// <response code="422">The row is the current holder.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteDioceseLeadership)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.DioceseLeadership.DeleteDioceseLeadershipSummary, Description = DioceseSwaggerOperationDocs.DioceseLeadership.DeleteDioceseLeadershipDescription)]
        public async Task<IActionResult> DeleteDioceseLeadership([FromQuery] DioceseLeadershipKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return ApiResultArgs(await service.DeleteDioceseLeadershipAsync(key.Id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
