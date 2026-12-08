namespace CatholicConnect.Parish.API.Controllers.ParishCalendar
{
    /// <summary>
    /// API controller for the Parish Calendar of the Parish microservice (menu "Parish Calendar", feature 58, "Liturgy Calendar" until script 851): every entry
    /// of the parish in a date range by category, and the calendar items added from the calendar. The readings of one day are read through
    /// LiturgyCalendarController.
    /// Service Responsibility:
    /// - IParishCalendarService returns ResultArgs.
    /// </summary>
    /// <param name="service">The Parish Calendar service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.ParishCalendar)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishCalendar.ControllerDescription)]
    public class ParishCalendarController(IParishCalendarService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every entry of the parish in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The month and list views of the Parish Calendar.
        /// Request Flow: Client API GET -> ParishCalendarController.GetParishCalendar() -> IParishCalendarService.GetCalendarAsync() -> Database.
        /// Validation Details: ParishCalendarQueryDTOValidator runs before the action (at most 62 days); FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishCalendarService.GetCalendarAsync().
        /// Response Details: Standard ResultArgs holding a list of ParishCalendarEntryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>The entries.</returns>
        /// <response code="200">The entries.</response>
        /// <response code="400">The range is missing, reversed or longer than 62 days.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishCalendar)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCalendar.GetParishCalendarSummary, Description = ParishSwaggerOperationDocs.ParishCalendar.GetParishCalendarDescription)]
        public async Task<IActionResult> GetParishCalendar([FromQuery] ParishCalendarQueryDTO query)
        {
            return ApiResultArgs(await service.GetCalendarAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active categories of the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: The category filters, the colour coding and the Category select of the item form.
        /// Request Flow: Client API GET -> ParishCalendarController.GetParishCalendarOptions() -> IParishCalendarService.GetCategoriesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishCalendarService.GetCategoriesAsync().
        /// Response Details: Standard ResultArgs holding a list of CalendarCategoryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories.</returns>
        /// <response code="200">The categories.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishCalendarOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCalendar.GetParishCalendarOptionsSummary, Description = ParishSwaggerOperationDocs.ParishCalendar.GetParishCalendarOptionsDescription)]
        public async Task<IActionResult> GetParishCalendarOptions()
        {
            return ApiResultArgs(await service.GetCategoriesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: The details dialog and the edit form.
        /// Request Flow: Client API GET -> ParishCalendarController.GetCalendarItem() -> IParishCalendarService.GetCalendarItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishCalendarService.GetCalendarItemAsync().
        /// Response Details: Standard ResultArgs holding a CalendarItemResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not an item of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCalendarItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCalendar.GetCalendarItemSummary, Description = ParishSwaggerOperationDocs.ParishCalendar.GetCalendarItemDescription)]
        public async Task<IActionResult> GetCalendarItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCalendarItemAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Item form.
        /// Request Flow: Client API POST -> ParishCalendarController.SaveCalendarItem() -> IParishCalendarService.AddCalendarItemAsync() -> Database.
        /// Validation Details: CalendarItemDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishCalendarService.AddCalendarItemAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A field is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">Another item uses the location at the same time.</response>
        /// <response code="422">The category is not active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCalendarItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCalendar.SaveCalendarItemSummary, Description = ParishSwaggerOperationDocs.ParishCalendar.SaveCalendarItemDescription)]
        public async Task<IActionResult> SaveCalendarItem([FromBody] CalendarItemDTO input)
        {
            return ApiResultArgs(await service.AddCalendarItemAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> ParishCalendarController.UpdateCalendarItem() -> IParishCalendarService.UpdateCalendarItemAsync() -> Database.
        /// Validation Details: CalendarItemUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishCalendarService.UpdateCalendarItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A field is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Not an item of the parish.</response>
        /// <response code="409">Another item uses the location at the same time.</response>
        /// <response code="422">The category is not active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateCalendarItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCalendar.UpdateCalendarItemSummary, Description = ParishSwaggerOperationDocs.ParishCalendar.UpdateCalendarItemDescription)]
        public async Task<IActionResult> UpdateCalendarItem([FromBody] CalendarItemUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateCalendarItemAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the item details.
        /// Request Flow: Client API DELETE -> ParishCalendarController.DeleteCalendarItem() -> IParishCalendarService.DeleteCalendarItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishCalendarService.DeleteCalendarItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Not an item of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCalendarItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishCalendar.DeleteCalendarItemSummary, Description = ParishSwaggerOperationDocs.ParishCalendar.DeleteCalendarItemDescription)]
        public async Task<IActionResult> DeleteCalendarItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCalendarItemAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
