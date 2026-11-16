namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the schedule items of the worship services of the Parish microservice (the Worship Services page's right, feature 92): the title,
    /// duration, order number, team, led by, status and songs of each item. Every action needs a signed-in user with the right on the feature: Read Only may
    /// read, Read/Write may also change.
    /// Service Responsibility:
    /// - IWorshipServiceItemService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.WorshipServices)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipServiceItem.ControllerDescription)]
    public class WorshipServiceItemController(IWorshipServiceItemService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the schedule items of a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The Schedule grid of a service.
        /// Request Flow: Client API GET -> WorshipServiceItemController.GetWorshipServiceItems() -> IWorshipServiceItemService.GetItemsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceItemService.GetItemsAsync().
        /// Response Details: Standard ResultArgs holding the items with status 200 (none for a service that is not the parish's), or 401, 403, 500.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The items.</returns>
        /// <response code="200">The items.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipServiceItems)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipServiceItem.GetWorshipServiceItemsSummary, Description = ParishSwaggerOperationDocs.WorshipServiceItem.GetWorshipServiceItemsDescription)]
        public async Task<IActionResult> GetWorshipServiceItems([FromQuery] int serviceId)
        {
            return ApiResultArgs(await service.GetItemsAsync(serviceId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one schedule item with its song ids.
        /// </summary>
        /// <remarks>
        /// Purpose: The schedule item form in edit mode.
        /// Request Flow: Client API GET -> WorshipServiceItemController.GetWorshipServiceItem() -> IWorshipServiceItemService.GetItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceItemService.GetItemAsync().
        /// Response Details: Standard ResultArgs holding WorshipServiceItemResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such item of a service of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipServiceItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipServiceItem.GetWorshipServiceItemSummary, Description = ParishSwaggerOperationDocs.WorshipServiceItem.GetWorshipServiceItemDescription)]
        public async Task<IActionResult> GetWorshipServiceItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetItemAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the schedule item form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Team and Songs selects.
        /// Request Flow: Client API GET -> WorshipServiceItemController.GetWorshipServiceItemOptions() -> IWorshipServiceItemService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceItemService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding WorshipServiceItemOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipServiceItemOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipServiceItem.GetWorshipServiceItemOptionsSummary, Description = ParishSwaggerOperationDocs.WorshipServiceItem.GetWorshipServiceItemOptionsDescription)]
        public async Task<IActionResult> GetWorshipServiceItemOptions([FromQuery] int serviceId)
        {
            return ApiResultArgs(await service.GetOptionsAsync(serviceId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a schedule item to a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule item form in add mode.
        /// Request Flow: Client API POST -> WorshipServiceItemController.SaveWorshipServiceItem() -> IWorshipServiceItemService.AddItemAsync() -> Database.
        /// Validation Details: WorshipServiceItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceItemService.AddItemAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the service.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The service is not a service of the parish.</response>
        /// <response code="409">The order number exists in the service.</response>
        /// <response code="422">The team is not a team of the service, or a song is not a song of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveWorshipServiceItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipServiceItem.SaveWorshipServiceItemSummary, Description = ParishSwaggerOperationDocs.WorshipServiceItem.SaveWorshipServiceItemDescription)]
        public async Task<IActionResult> SaveWorshipServiceItem([FromBody] WorshipServiceItemDTO input)
        {
            return ApiResultArgs(await service.AddItemAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the schedule item form in edit mode.
        /// Request Flow: Client API PUT -> WorshipServiceItemController.UpdateWorshipServiceItem() -> IWorshipServiceItemService.UpdateItemAsync() -> Database.
        /// Validation Details: WorshipServiceItemUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceItemService.UpdateItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item of a service of the parish.</response>
        /// <response code="409">The order number exists in the service.</response>
        /// <response code="422">The team is not a team of the service, or a song is not a song of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateWorshipServiceItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipServiceItem.UpdateWorshipServiceItemSummary, Description = ParishSwaggerOperationDocs.WorshipServiceItem.UpdateWorshipServiceItemDescription)]
        public async Task<IActionResult> UpdateWorshipServiceItem([FromBody] WorshipServiceItemUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateItemAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a schedule item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Schedule grid.
        /// Request Flow: Client API DELETE -> WorshipServiceItemController.DeleteWorshipServiceItem() -> IWorshipServiceItemService.DeleteItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipServiceItemService.DeleteItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item of a service of the parish.</response>
        /// <response code="409">A rehearsal uses the item.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteWorshipServiceItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipServiceItem.DeleteWorshipServiceItemSummary, Description = ParishSwaggerOperationDocs.WorshipServiceItem.DeleteWorshipServiceItemDescription)]
        public async Task<IActionResult> DeleteWorshipServiceItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteItemAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
