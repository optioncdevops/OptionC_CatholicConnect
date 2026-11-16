namespace CatholicConnect.Parish.API.Controllers.MassSchedule
{
    /// <summary>
    /// API controller for the mass schedule of the Parish microservice (menu "Mass Schedule", feature 57): the schedules of the signed-in parish and of its
    /// mission parishes (P47), with their days, times, places and languages, and the places of the parish. Every action needs a signed-in user with the right on
    /// the feature: Read Only may read, Read/Write may also change (the legacy controller was anonymous, MS-1).
    /// Service Responsibility:
    /// - IMassScheduleService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MassSchedule)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MassSchedule.ControllerDescription)]
    public class MassScheduleController(IMassScheduleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the parish and its mission parishes with their schedule counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The first grid of the Mass Schedule page.
        /// Request Flow: Client API GET -> MassScheduleController.GetMassChurches() -> IMassScheduleService.GetChurchesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.GetChurchesAsync().
        /// Response Details: Standard ResultArgs holding the churches with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The churches.</returns>
        /// <response code="200">The churches.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassChurches)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.GetMassChurchesSummary, Description = ParishSwaggerOperationDocs.MassSchedule.GetMassChurchesDescription)]
        public async Task<IActionResult> GetMassChurches()
        {
            return ApiResultArgs(await service.GetChurchesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the schedule of one church, one row per time.
        /// </summary>
        /// <remarks>
        /// Purpose: The schedule grid and the read-only view of a church.
        /// Request Flow: Client API GET -> MassScheduleController.GetMassSchedule() -> IMassScheduleService.GetScheduleAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.GetScheduleAsync().
        /// Response Details: Standard ResultArgs holding the rows with status 200 (none for a church that is not in scope), or 401, 403, 500.
        /// </remarks>
        /// <param name="churchId">The parish or one of its mission parishes.</param>
        /// <returns>The rows.</returns>
        /// <response code="200">The rows.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassSchedule)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.GetMassScheduleSummary, Description = ParishSwaggerOperationDocs.MassSchedule.GetMassScheduleDescription)]
        public async Task<IActionResult> GetMassSchedule([FromQuery] int churchId)
        {
            return ApiResultArgs(await service.GetScheduleAsync(churchId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one schedule with its days and times.
        /// </summary>
        /// <remarks>
        /// Purpose: The schedule dialog in edit mode.
        /// Request Flow: Client API GET -> MassScheduleController.GetMassScheduleEntry() -> IMassScheduleService.GetMassScheduleAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.GetMassScheduleAsync().
        /// Response Details: Standard ResultArgs holding MassScheduleResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>The schedule.</returns>
        /// <response code="200">The schedule.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such schedule of the parish or its mission parishes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassScheduleEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.GetMassScheduleEntrySummary, Description = ParishSwaggerOperationDocs.MassSchedule.GetMassScheduleEntryDescription)]
        public async Task<IActionResult> GetMassScheduleEntry([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMassScheduleAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the schedule form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Type, Days, Place and Language selects.
        /// Request Flow: Client API GET -> MassScheduleController.GetMassScheduleOptions() -> IMassScheduleService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding MassScheduleOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassScheduleOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.GetMassScheduleOptionsSummary, Description = ParishSwaggerOperationDocs.MassSchedule.GetMassScheduleOptionsDescription)]
        public async Task<IActionResult> GetMassScheduleOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the places of the parish with their usage.
        /// </summary>
        /// <remarks>
        /// Purpose: The Schedule Location grid.
        /// Request Flow: Client API GET -> MassScheduleController.GetMassPlaces() -> IMassScheduleService.GetPlacesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.GetPlacesAsync().
        /// Response Details: Standard ResultArgs holding the places with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The places.</returns>
        /// <response code="200">The places.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMassPlaces)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.GetMassPlacesSummary, Description = ParishSwaggerOperationDocs.MassSchedule.GetMassPlacesDescription)]
        public async Task<IActionResult> GetMassPlaces()
        {
            return ApiResultArgs(await service.GetPlacesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a schedule.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule dialog in add mode.
        /// Request Flow: Client API POST -> MassScheduleController.SaveMassSchedule() -> IMassScheduleService.AddMassScheduleAsync() -> Database.
        /// Validation Details: MassScheduleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.AddMassScheduleAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the church and the type.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The church is not the parish or one of its mission parishes.</response>
        /// <response code="409">The schedule exists (a second daily schedule, a day already used, a date already used).</response>
        /// <response code="422">The days do not fit the type, a place or a language is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMassSchedule)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.SaveMassScheduleSummary, Description = ParishSwaggerOperationDocs.MassSchedule.SaveMassScheduleDescription)]
        public async Task<IActionResult> SaveMassSchedule([FromBody] MassScheduleDTO input)
        {
            return ApiResultArgs(await service.AddMassScheduleAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds (Id 0) or renames a place.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Schedule Location dialog (the legacy saved both with one action).
        /// Request Flow: Client API POST -> MassScheduleController.SaveMassPlace() -> IMassScheduleService.SavePlaceAsync() -> Database.
        /// Validation Details: MassPlaceDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.SavePlaceAsync().
        /// Response Details: Standard ResultArgs with status 201 (an add, with the id) or 200 (a rename), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The place.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Renamed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">The name is missing or too long.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such place of the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMassPlace)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.SaveMassPlaceSummary, Description = ParishSwaggerOperationDocs.MassSchedule.SaveMassPlaceDescription)]
        public async Task<IActionResult> SaveMassPlace([FromBody] MassPlaceDTO input)
        {
            return ApiResultArgs(await service.SavePlaceAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule dialog in edit mode.
        /// Request Flow: Client API PUT -> MassScheduleController.UpdateMassSchedule() -> IMassScheduleService.UpdateMassScheduleAsync() -> Database.
        /// Validation Details: MassScheduleUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.UpdateMassScheduleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such schedule of the parish or its mission parishes.</response>
        /// <response code="409">The schedule exists.</response>
        /// <response code="422">The days do not fit the type, a place or a language is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMassSchedule)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.UpdateMassScheduleSummary, Description = ParishSwaggerOperationDocs.MassSchedule.UpdateMassScheduleDescription)]
        public async Task<IActionResult> UpdateMassSchedule([FromBody] MassScheduleUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMassScheduleAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a schedule.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the schedule grid.
        /// Request Flow: Client API DELETE -> MassScheduleController.DeleteMassSchedule() -> IMassScheduleService.DeleteMassScheduleAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.DeleteMassScheduleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such schedule of the parish or its mission parishes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMassSchedule)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.DeleteMassScheduleSummary, Description = ParishSwaggerOperationDocs.MassSchedule.DeleteMassScheduleDescription)]
        public async Task<IActionResult> DeleteMassSchedule([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMassScheduleAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a place.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Schedule Location grid.
        /// Request Flow: Client API DELETE -> MassScheduleController.DeleteMassPlace() -> IMassScheduleService.DeletePlaceAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMassScheduleService.DeletePlaceAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The place identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such place of the parish.</response>
        /// <response code="409">A schedule uses the place.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMassPlace)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MassSchedule.DeleteMassPlaceSummary, Description = ParishSwaggerOperationDocs.MassSchedule.DeleteMassPlaceDescription)]
        public async Task<IActionResult> DeleteMassPlace([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePlaceAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
