namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff rosary gatherings of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; reading needs the right on Prayer Content and
    /// saving or deleting needs Read/Write. Only the parish's own rows are listed and changed.
    /// Service Responsibility:
    /// - IParishRosaryGatheringService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The rosary gatherings service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishRosaryGathering.ControllerDescription)]
    public class ParishRosaryGatheringController(IParishRosaryGatheringService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own rosary gatherings.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of rosary gatherings on the Prayer Content tab.
        /// Request Flow: Client API GET -> ParishRosaryGatheringController.GetParishRosaryGatherings() -> IParishRosaryGatheringService.GetParishRosaryGatheringsAsync() -> Database.
        /// Validation Details: ParishRosaryGatheringQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishRosaryGatheringService.GetParishRosaryGatheringsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishRosaryGatherings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishRosaryGathering.GetParishRosaryGatheringsSummary, Description = ParishSwaggerOperationDocs.ParishRosaryGathering.GetParishRosaryGatheringsDescription)]
        public async Task<IActionResult> GetParishRosaryGatherings([FromQuery] ParishRosaryGatheringQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishRosaryGatheringsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the rosary gatherings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: Client API POST -> ParishRosaryGatheringController.SaveParishRosaryGathering() -> IParishRosaryGatheringService.SaveParishRosaryGatheringAsync() -> Database.
        /// Validation Details: ParishRosaryGatheringDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishRosaryGatheringService.SaveParishRosaryGatheringAsync().
        /// Response Details: Standard ResultArgs with status 201 (added) or 200 (changed), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveParishRosaryGathering)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishRosaryGathering.SaveParishRosaryGatheringSummary, Description = ParishSwaggerOperationDocs.ParishRosaryGathering.SaveParishRosaryGatheringDescription)]
        public async Task<IActionResult> SaveParishRosaryGathering([FromBody] ParishRosaryGatheringDTO input)
        {
            return ApiResultArgs(await service.SaveParishRosaryGatheringAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the rosary gatherings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: Client API DELETE -> ParishRosaryGatheringController.DeleteParishRosaryGathering() -> IParishRosaryGatheringService.DeleteParishRosaryGatheringAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishRosaryGatheringService.DeleteParishRosaryGatheringAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteParishRosaryGathering)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishRosaryGathering.DeleteParishRosaryGatheringSummary, Description = ParishSwaggerOperationDocs.ParishRosaryGathering.DeleteParishRosaryGatheringDescription)]
        public async Task<IActionResult> DeleteParishRosaryGathering([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteParishRosaryGatheringAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
