namespace CatholicConnect.Donor.API.Controllers.EventSetting
{
    /// <summary>
    /// API controller for Upcoming Events and Event Settings of the Admin's organisation (legacy get-upcoming-event-details, GetAllevents and
    /// SaveEventFundstatus; D-B.2, D-B.3, PHASE.md 1.1 Q6, Q8). Admin only; the organisation is always the one of the token and the role is
    /// re-checked on the server by DonorRoleAccessFilter.
    /// Service Responsibility:
    /// - IEventSettingService reads the upcoming events and the switches, saves the switches and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.EventSetting.ControllerDescription)]
    public class EventSettingController(IEventSettingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the upcoming fund-raising events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Upcoming Events (/upcoming-events).
        /// Request Flow: Client API GET -> EventSettingController.GetUpcoming() -> IEventSettingService.GetUpcomingAsync() -> Database.
        /// Validation Details: UpcomingEventQueryDTOValidator runs before the action (paging).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventSettingService.GetUpcomingAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of UpcomingEventResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name prefix), sortBy (start, name), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetUpcoming)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventSetting.GetUpcomingSummary, Description = DonorSwaggerOperationDocs.EventSetting.GetUpcomingDescription)]
        public async Task<IActionResult> GetUpcoming([FromQuery] UpcomingEventQueryDTO query)
        {
            return ApiResultArgs(await service.GetUpcomingAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the Event Settings switches of the organisation's fund-raising events.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Settings (/event-settings, menu 209).
        /// Request Flow: Client API GET -> EventSettingController.GetSettings() -> IEventSettingService.GetSettingsAsync() -> Database.
        /// Validation Details: EventSettingQueryDTOValidator runs before the action (paging).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventSettingService.GetSettingsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of EventSettingResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (name prefix), sortBy (name, start), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetSettings)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventSetting.GetSettingsSummary, Description = DonorSwaggerOperationDocs.EventSetting.GetSettingsDescription)]
        public async Task<IActionResult> GetSettings([FromQuery] EventSettingQueryDTO query)
        {
            return ApiResultArgs(await service.GetSettingsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the switches of events of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Event Settings.
        /// Request Flow: Client API PUT -> EventSettingController.SaveSettings() -> IEventSettingService.SaveSettingsAsync() -> Database.
        /// Validation Details: EventSettingSaveDTOValidator runs before the action (1 to 100 rows, an event once).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IEventSettingService.SaveSettingsAsync().
        /// Response Details: Standard ResultArgs holding an EventSettingSaveResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The switches.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">An event is not a fund-raising, not-deleted event of the organisation; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SaveSettings)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.EventSetting.SaveSettingsSummary, Description = DonorSwaggerOperationDocs.EventSetting.SaveSettingsDescription)]
        public async Task<IActionResult> SaveSettings([FromBody] EventSettingSaveDTO input)
        {
            return ApiResultArgs(await service.SaveSettingsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
