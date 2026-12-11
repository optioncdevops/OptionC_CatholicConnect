namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff livestream events of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; reading needs the right on Prayer Content and
    /// saving or deleting needs Read/Write.
    /// Service Responsibility:
    /// - ILivestreamEventService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The livestream events service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.LivestreamEvent.ControllerDescription)]
    public class LivestreamEventController(ILivestreamEventService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the livestream events of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of livestream events on the Prayer Content tab.
        /// Request Flow: Client API GET -> LivestreamEventController.GetLivestreamEvents() -> ILivestreamEventService.GetLivestreamEventsAsync() -> Database.
        /// Validation Details: LivestreamEventQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamEventService.GetLivestreamEventsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetLivestreamEvents)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LivestreamEvent.GetLivestreamEventsSummary, Description = ParishSwaggerOperationDocs.LivestreamEvent.GetLivestreamEventsDescription)]
        public async Task<IActionResult> GetLivestreamEvents([FromQuery] LivestreamEventQueryDTO query)
        {
            return ApiResultArgs(await service.GetLivestreamEventsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes livestream events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: Client API POST -> LivestreamEventController.SaveLivestreamEvent() -> ILivestreamEventService.SaveLivestreamEventAsync() -> Database.
        /// Validation Details: LivestreamEventDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamEventService.SaveLivestreamEventAsync().
        /// Response Details: Standard ResultArgs with status 201 (added) or 200 (changed), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="409">The slot or the hours already exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveLivestreamEvent)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LivestreamEvent.SaveLivestreamEventSummary, Description = ParishSwaggerOperationDocs.LivestreamEvent.SaveLivestreamEventDescription)]
        public async Task<IActionResult> SaveLivestreamEvent([FromBody] LivestreamEventDTO input)
        {
            return ApiResultArgs(await service.SaveLivestreamEventAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the livestream events.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: Client API DELETE -> LivestreamEventController.DeleteLivestreamEvent() -> ILivestreamEventService.DeleteLivestreamEventAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILivestreamEventService.DeleteLivestreamEventAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteLivestreamEvent)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.LivestreamEvent.DeleteLivestreamEventSummary, Description = ParishSwaggerOperationDocs.LivestreamEvent.DeleteLivestreamEventDescription)]
        public async Task<IActionResult> DeleteLivestreamEvent([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteLivestreamEventAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
