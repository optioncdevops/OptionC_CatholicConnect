namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the rehearsals of the worship services of the Parish microservice (the Worship Services page's right, feature 92): the title, schedule
    /// item, date, times, status and description of each rehearsal. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change.
    /// Service Responsibility:
    /// - IRehearsalService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.WorshipServices)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Rehearsal.ControllerDescription)]
    public class RehearsalController(IRehearsalService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the rehearsals of a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The Rehearsals grid of a service.
        /// Request Flow: Client API GET -> RehearsalController.GetRehearsals() -> IRehearsalService.GetRehearsalsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRehearsalService.GetRehearsalsAsync().
        /// Response Details: Standard ResultArgs holding the rehearsals with status 200 (none for a service that is not the parish's), or 401, 403, 500.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The rehearsals.</returns>
        /// <response code="200">The rehearsals.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRehearsals)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rehearsal.GetRehearsalsSummary, Description = ParishSwaggerOperationDocs.Rehearsal.GetRehearsalsDescription)]
        public async Task<IActionResult> GetRehearsals([FromQuery] int serviceId)
        {
            return ApiResultArgs(await service.GetRehearsalsAsync(serviceId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: The rehearsal form in edit mode.
        /// Request Flow: Client API GET -> RehearsalController.GetRehearsal() -> IRehearsalService.GetRehearsalAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRehearsalService.GetRehearsalAsync().
        /// Response Details: Standard ResultArgs holding RehearsalResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>The rehearsal.</returns>
        /// <response code="200">The rehearsal.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such rehearsal of a service of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRehearsal)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rehearsal.GetRehearsalSummary, Description = ParishSwaggerOperationDocs.Rehearsal.GetRehearsalDescription)]
        public async Task<IActionResult> GetRehearsal([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRehearsalAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the schedule items of a worship service for the Schedule select of the rehearsal form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Schedule select.
        /// Request Flow: Client API GET -> RehearsalController.GetRehearsalOptions() -> IRehearsalService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRehearsalService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding the items (WorshipItemOptionResult) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The items.</returns>
        /// <response code="200">The items.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRehearsalOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rehearsal.GetRehearsalOptionsSummary, Description = ParishSwaggerOperationDocs.Rehearsal.GetRehearsalOptionsDescription)]
        public async Task<IActionResult> GetRehearsalOptions([FromQuery] int serviceId)
        {
            return ApiResultArgs(await service.GetOptionsAsync(serviceId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a rehearsal to a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the rehearsal form in add mode.
        /// Request Flow: Client API POST -> RehearsalController.SaveRehearsal() -> IRehearsalService.AddRehearsalAsync() -> Database.
        /// Validation Details: RehearsalDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRehearsalService.AddRehearsalAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the service.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The service is not a service of the parish.</response>
        /// <response code="422">The schedule item is not an item of the service.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveRehearsal)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rehearsal.SaveRehearsalSummary, Description = ParishSwaggerOperationDocs.Rehearsal.SaveRehearsalDescription)]
        public async Task<IActionResult> SaveRehearsal([FromBody] RehearsalDTO input)
        {
            return ApiResultArgs(await service.AddRehearsalAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the rehearsal form in edit mode.
        /// Request Flow: Client API PUT -> RehearsalController.UpdateRehearsal() -> IRehearsalService.UpdateRehearsalAsync() -> Database.
        /// Validation Details: RehearsalUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRehearsalService.UpdateRehearsalAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such rehearsal of a service of the parish.</response>
        /// <response code="422">The schedule item is not an item of the service.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateRehearsal)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rehearsal.UpdateRehearsalSummary, Description = ParishSwaggerOperationDocs.Rehearsal.UpdateRehearsalDescription)]
        public async Task<IActionResult> UpdateRehearsal([FromBody] RehearsalUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateRehearsalAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Rehearsals grid.
        /// Request Flow: Client API DELETE -> RehearsalController.DeleteRehearsal() -> IRehearsalService.DeleteRehearsalAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRehearsalService.DeleteRehearsalAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such rehearsal of a service of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteRehearsal)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Rehearsal.DeleteRehearsalSummary, Description = ParishSwaggerOperationDocs.Rehearsal.DeleteRehearsalDescription)]
        public async Task<IActionResult> DeleteRehearsal([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteRehearsalAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
