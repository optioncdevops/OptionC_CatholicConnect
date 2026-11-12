namespace CatholicConnect.Parish.API.Controllers.MissionParish
{
    /// <summary>
    /// API controller for the Mission Parishes screens of the Parish microservice (menu feature "Mission Parishes"): the mission parishes of the signed-in
    /// user's parish. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IMissionParishService applies the business rules and returns ResultArgs; the main parish is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MissionParishes)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MissionParish.ControllerDescription)]
    public class MissionParishController(IMissionParishService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the mission parishes of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid (server-side paging, search and sort).
        /// Request Flow: Client API GET -> MissionParishController.GetMissionParishes() -> IMissionParishService.GetMissionParishListAsync() -> Database.
        /// Validation Details: MissionParishQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.GetMissionParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MissionParishBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMissionParishes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MissionParish.GetMissionParishesSummary, Description = ParishSwaggerOperationDocs.MissionParish.GetMissionParishesDescription)]
        public async Task<IActionResult> GetMissionParishes([FromQuery] MissionParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetMissionParishListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> MissionParishController.GetMissionParish() -> IMissionParishService.GetMissionParishByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.GetMissionParishByIdAsync().
        /// Response Details: Standard ResultArgs holding a MissionParishResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The mission parish.</returns>
        /// <response code="200">The mission parish.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such mission parish in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMissionParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MissionParish.GetMissionParishSummary, Description = ParishSwaggerOperationDocs.MissionParish.GetMissionParishDescription)]
        public async Task<IActionResult> GetMissionParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMissionParishByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists and the code setting of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects and decide whether the Id field is shown.
        /// Request Flow: Client API GET -> MissionParishController.GetOptions() -> IMissionParishService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MissionParishOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMissionParishOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MissionParish.GetOptionsSummary, Description = ParishSwaggerOperationDocs.MissionParish.GetOptionsDescription)]
        public async Task<IActionResult> GetOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a mission parish to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> MissionParishController.SaveMissionParish() -> IMissionParishService.AddMissionParishAsync() -> Database.
        /// Validation Details: MissionParishDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.AddMissionParishAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The code or e-mail is used by another parish.</response>
        /// <response code="422">The code is missing, the parish cannot have mission parishes, or the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMissionParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MissionParish.SaveMissionParishSummary, Description = ParishSwaggerOperationDocs.MissionParish.SaveMissionParishDescription)]
        public async Task<IActionResult> SaveMissionParish([FromBody] MissionParishDTO input)
        {
            return ApiResultArgs(await service.AddMissionParishAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> MissionParishController.UpdateMissionParish() -> IMissionParishService.UpdateMissionParishAsync() -> Database.
        /// Validation Details: MissionParishUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.UpdateMissionParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such mission parish in the parish.</response>
        /// <response code="409">The e-mail is used by another parish.</response>
        /// <response code="422">The state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMissionParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MissionParish.UpdateMissionParishSummary, Description = ParishSwaggerOperationDocs.MissionParish.UpdateMissionParishDescription)]
        public async Task<IActionResult> UpdateMissionParish([FromBody] MissionParishUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMissionParishAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a mission parish of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> MissionParishController.DeleteMissionParish() -> IMissionParishService.DeleteMissionParishAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMissionParishService.DeleteMissionParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The mission parish identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such mission parish in the parish.</response>
        /// <response code="409">Users are attached to the mission parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMissionParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MissionParish.DeleteMissionParishSummary, Description = ParishSwaggerOperationDocs.MissionParish.DeleteMissionParishDescription)]
        public async Task<IActionResult> DeleteMissionParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMissionParishAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
