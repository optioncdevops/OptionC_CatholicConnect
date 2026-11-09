namespace CatholicConnect.Diocese.API.Controllers.MissionParish
{
    /// <summary>
    /// API controller for the mission parishes of the signed-in user's diocese in the Diocese microservice (menu feature "Mission Parish").
    /// Service Responsibility:
    /// - IMissionParishService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.MissionParish)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.MissionParish.ControllerDescription)]
    public class MissionParishController(IMissionParishService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's mission parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The mission parish list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> MissionParishController.GetMissionParishes() -> IMissionParishService.GetMissionParishListAsync() -> Database.
        /// Validation Details: MissionParishQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.GetMissionParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MissionParishBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMissionParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MissionParish.GetMissionParishesSummary, Description = DioceseSwaggerOperationDocs.MissionParish.GetMissionParishesDescription)]
        public async Task<IActionResult> GetMissionParishes([FromQuery] MissionParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetMissionParishListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the mission parish edit form.
        /// Request Flow: Client API GET -> MissionParishController.GetMissionParish() -> IMissionParishService.GetMissionParishByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.GetMissionParishByIdAsync().
        /// Response Details: Standard ResultArgs holding a MissionParishResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The mission parish.</returns>
        /// <response code="200">The mission parish.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such mission parish in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMissionParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MissionParish.GetMissionParishSummary, Description = DioceseSwaggerOperationDocs.MissionParish.GetMissionParishDescription)]
        public async Task<IActionResult> GetMissionParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMissionParishByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the mission parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish, country and state lists and tell the form whether the Id is typed.
        /// Request Flow: Client API GET -> MissionParishController.GetMissionParishOptions() -> IMissionParishService.GetMissionParishOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.GetMissionParishOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MissionParishOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMissionParishOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MissionParish.GetMissionParishOptionsSummary, Description = DioceseSwaggerOperationDocs.MissionParish.GetMissionParishOptionsDescription)]
        public async Task<IActionResult> GetMissionParishOptions()
        {
            return ApiResultArgs(await service.GetMissionParishOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> MissionParishController.SaveMissionParish() -> IMissionParishService.AddMissionParishAsync() -> Database.
        /// Validation Details: MissionParishDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.AddMissionParishAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new mission parish.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The id or e-mail is already used.</response>
        /// <response code="422">The id is missing, or the parish or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveMissionParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MissionParish.SaveMissionParishSummary, Description = DioceseSwaggerOperationDocs.MissionParish.SaveMissionParishDescription)]
        public async Task<IActionResult> SaveMissionParish([FromBody] MissionParishDTO input)
        {
            return ApiResultArgs(await service.AddMissionParishAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> MissionParishController.UpdateMissionParish() -> IMissionParishService.UpdateMissionParishAsync() -> Database.
        /// Validation Details: MissionParishUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.UpdateMissionParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such mission parish in the diocese.</response>
        /// <response code="409">The e-mail is already used.</response>
        /// <response code="422">The parish or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateMissionParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MissionParish.UpdateMissionParishSummary, Description = DioceseSwaggerOperationDocs.MissionParish.UpdateMissionParishDescription)]
        public async Task<IActionResult> UpdateMissionParish([FromBody] MissionParishUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMissionParishAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mission parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> MissionParishController.DeleteMissionParish() -> IMissionParishService.DeleteMissionParishAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.DeleteMissionParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such mission parish in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteMissionParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.MissionParish.DeleteMissionParishSummary, Description = DioceseSwaggerOperationDocs.MissionParish.DeleteMissionParishDescription)]
        public async Task<IActionResult> DeleteMissionParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMissionParishAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
