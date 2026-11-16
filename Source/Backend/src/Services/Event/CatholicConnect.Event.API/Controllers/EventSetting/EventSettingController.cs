namespace CatholicConnect.Event.API.Controllers.EventSetting
{
    /// <summary>
    /// API controller for the event settings (the nine module switches of one event). Every action needs a signed-in user with the right on the Event Settings
    /// feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IEventSettingService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.EventSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.EventSetting.ControllerDescription)]
    public class EventSettingController(IEventSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the module switches of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Event Settings page.
        /// Request Flow: Client API GET -> EventSettingController.GetEventSetting() -> IEventSettingService.GetEventSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Event Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventSettingService.GetEventSettingAsync().
        /// Response Details: Standard ResultArgs holding an EventSettingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the Event Settings feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetEventSetting)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventSetting.GetEventSettingSummary, Description = EventSwaggerOperationDocs.EventSetting.GetEventSettingDescription)]
        public async Task<IActionResult> GetEventSetting([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetEventSettingAsync(eventId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the module switches of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Changes button of the Event Settings page.
        /// Request Flow: Client API PUT -> EventSettingController.UpdateEventSetting() -> IEventSettingService.UpdateEventSettingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Event Settings feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventSettingService.UpdateEventSettingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The nine switches.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the Event Settings feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The Discounts switch of a Completed event cannot change.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateEventSetting)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.EventSetting.UpdateEventSettingSummary, Description = EventSwaggerOperationDocs.EventSetting.UpdateEventSettingDescription)]
        public async Task<IActionResult> UpdateEventSetting([FromQuery] int eventId, [FromBody] EventSettingDTO input)
        {
            return ApiResultArgs(await service.UpdateEventSettingAsync(eventId, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
