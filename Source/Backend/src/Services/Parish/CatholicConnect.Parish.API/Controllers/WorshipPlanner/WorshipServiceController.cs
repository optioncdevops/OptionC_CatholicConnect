namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the worship services of the Parish microservice (menu "Worship Services", feature 92): the services of the signed-in parish with their
    /// title, date, times, place and schedule memo, the template flag (P50) and the clone (P53). Every action needs a signed-in user with the right on the
    /// feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IWorshipServiceService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.WorshipServices)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipService.ControllerDescription)]
    public class WorshipServiceController(IWorshipServiceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the worship services.
        /// </summary>
        /// <remarks>
        /// Purpose: The Worship Services grid (server-side paging, search, sort).
        /// Request Flow: Client API GET -> WorshipServiceController.GetWorshipServices() -> IWorshipServiceService.GetServicesAsync() -> Database.
        /// Validation Details: WorshipServiceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.GetServicesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of WorshipServiceListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipServices)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.GetWorshipServicesSummary, Description = ParishSwaggerOperationDocs.WorshipService.GetWorshipServicesDescription)]
        public async Task<IActionResult> GetWorshipServices([FromQuery] WorshipServiceQueryDTO query)
        {
            return ApiResultArgs(await service.GetServicesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The service form in edit mode and the service page header.
        /// Request Flow: Client API GET -> WorshipServiceController.GetWorshipService() -> IWorshipServiceService.GetServiceAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.GetServiceAsync().
        /// Response Details: Standard ResultArgs holding WorshipServiceResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The service identifier.</param>
        /// <returns>The service.</returns>
        /// <response code="200">The service.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such service of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipService)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.GetWorshipServiceSummary, Description = ParishSwaggerOperationDocs.WorshipService.GetWorshipServiceDescription)]
        public async Task<IActionResult> GetWorshipService([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetServiceAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the default times that prefill a new service.
        /// </summary>
        /// <remarks>
        /// Purpose: The service form in add mode (P48: the worship settings now prefill the start and end).
        /// Request Flow: Client API GET -> WorshipServiceController.GetWorshipServiceOptions() -> IWorshipServiceService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding WorshipSettingResult (all null when none are saved) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The default times.</returns>
        /// <response code="200">The default times.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipServiceOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.GetWorshipServiceOptionsSummary, Description = ParishSwaggerOperationDocs.WorshipService.GetWorshipServiceOptionsDescription)]
        public async Task<IActionResult> GetWorshipServiceOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the service form in add mode.
        /// Request Flow: Client API POST -> WorshipServiceController.SaveWorshipService() -> IWorshipServiceService.AddServiceAsync() -> Database.
        /// Validation Details: WorshipServiceDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.AddServiceAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The title exists, or another service starts at the same date and time.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveWorshipService)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.SaveWorshipServiceSummary, Description = ParishSwaggerOperationDocs.WorshipService.SaveWorshipServiceDescription)]
        public async Task<IActionResult> SaveWorshipService([FromBody] WorshipServiceDTO input)
        {
            return ApiResultArgs(await service.AddServiceAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Clones a worship service with its teams, members, schedule items, songs and rehearsals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clone action of the services and templates grids (P53).
        /// Request Flow: Client API POST -> WorshipServiceController.CloneWorshipService() -> IWorshipServiceService.CloneServiceAsync() -> Database.
        /// Validation Details: WorshipServiceCloneDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.CloneServiceAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The new service and the source.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Cloned.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The source is not a service of the parish.</response>
        /// <response code="409">The title exists, or another service starts at the same date and time.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CloneWorshipService)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.CloneWorshipServiceSummary, Description = ParishSwaggerOperationDocs.WorshipService.CloneWorshipServiceDescription)]
        public async Task<IActionResult> CloneWorshipService([FromBody] WorshipServiceCloneDTO input)
        {
            return ApiResultArgs(await service.CloneServiceAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a worship service and its template flag.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the service form in edit mode.
        /// Request Flow: Client API PUT -> WorshipServiceController.UpdateWorshipService() -> IWorshipServiceService.UpdateServiceAsync() -> Database.
        /// Validation Details: WorshipServiceUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.UpdateServiceAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such service of the parish.</response>
        /// <response code="409">The title exists, or another service starts at the same date and time.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateWorshipService)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.UpdateWorshipServiceSummary, Description = ParishSwaggerOperationDocs.WorshipService.UpdateWorshipServiceDescription)]
        public async Task<IActionResult> UpdateWorshipService([FromBody] WorshipServiceUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateServiceAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the services grid.
        /// Request Flow: Client API DELETE -> WorshipServiceController.DeleteWorshipService() -> IWorshipServiceService.DeleteServiceAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceService.DeleteServiceAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The service identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such service of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteWorshipService)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipService.DeleteWorshipServiceSummary, Description = ParishSwaggerOperationDocs.WorshipService.DeleteWorshipServiceDescription)]
        public async Task<IActionResult> DeleteWorshipService([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteServiceAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
