namespace CatholicConnect.Event.API.Controllers.InKindItem
{
    /// <summary>
    /// API controller for the in-kind gift items of an event of the signed-in user's parish and the donor gifts recorded against each item: the item list, the item form,
    /// activate / deactivate and the gifts of an item. The items and gifts are the Event service's own records (decision P8-1). Every action needs a signed-in user with
    /// the right on the In-Kind Gifts feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IInKindItemService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.InKindGifts)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.InKindItem.ControllerDescription)]
    public class InKindItemController(IInKindItemService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the in-kind items of an event with the header.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Kind Gifts page.
        /// Request Flow: Client API GET -> InKindItemController.GetInKindItems() -> IInKindItemService.GetInKindItemListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.GetInKindItemListAsync().
        /// Response Details: Standard ResultArgs holding an InKindItemListResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The items and the header.</returns>
        /// <response code="200">The list.</response>
        /// <response code="403">No right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetInKindItems)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.GetInKindItemsSummary, Description = EventSwaggerOperationDocs.InKindItem.GetInKindItemsDescription)]
        public async Task<IActionResult> GetInKindItems([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetInKindItemListAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one in-kind item of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit item form.
        /// Request Flow: Client API GET -> InKindItemController.GetInKindItemById() -> IInKindItemService.GetInKindItemByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.GetInKindItemByIdAsync().
        /// Response Details: Standard ResultArgs holding an InKindItemFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="403">No right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such item of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetInKindItemById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.GetInKindItemByIdSummary, Description = EventSwaggerOperationDocs.InKindItem.GetInKindItemByIdDescription)]
        public async Task<IActionResult> GetInKindItemById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetInKindItemByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the donor gifts of an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor gifts dialog (the legacy "View In Kind Gifts" modal).
        /// Request Flow: Client API GET -> InKindItemController.GetInKindGifts() -> IInKindItemService.GetInKindGiftListAsync() -> Database.
        /// Validation Details: InKindGiftQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.GetInKindGiftListAsync().
        /// Response Details: Standard ResultArgs holding an InKindGiftPage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, the item, paging, search and sort values.</param>
        /// <returns>The page, the total count and the item header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such item of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetInKindGifts)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.GetInKindGiftsSummary, Description = EventSwaggerOperationDocs.InKindItem.GetInKindGiftsDescription)]
        public async Task<IActionResult> GetInKindGifts([FromQuery] InKindGiftQueryDTO query)
        {
            return ApiResultArgs(await service.GetInKindGiftListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one donor gift of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit gift form.
        /// Request Flow: Client API GET -> InKindItemController.GetInKindGiftById() -> IInKindItemService.GetInKindGiftByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.GetInKindGiftByIdAsync().
        /// Response Details: Standard ResultArgs holding an InKindGiftResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The gift.</returns>
        /// <response code="200">The gift.</response>
        /// <response code="403">No right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such gift of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetInKindGiftById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.GetInKindGiftByIdSummary, Description = EventSwaggerOperationDocs.InKindItem.GetInKindGiftByIdDescription)]
        public async Task<IActionResult> GetInKindGiftById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetInKindGiftByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an in-kind item to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add item form.
        /// Request Flow: Client API POST -> InKindItemController.SaveInKindItem() -> IInKindItemService.AddInKindItemAsync() -> Database.
        /// Validation Details: InKindItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.AddInKindItemAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The name is used, the event is Completed, its module is switched off or it has 200 items.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveInKindItem)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.SaveInKindItemSummary, Description = EventSwaggerOperationDocs.InKindItem.SaveInKindItemDescription)]
        public async Task<IActionResult> SaveInKindItem([FromQuery] int eventId, [FromBody] InKindItemDTO input)
        {
            return ApiResultArgs(await service.AddInKindItemAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a donor gift to an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add gift form.
        /// Request Flow: Client API POST -> InKindItemController.SaveInKindGift() -> IInKindItemService.AddInKindGiftAsync() -> Database.
        /// Validation Details: InKindGiftDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.AddInKindGiftAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such event or item in the parish.</response>
        /// <response code="409">The event is Completed, its module is switched off or the item is inactive.</response>
        /// <response code="422">The date is in the future.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveInKindGift)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.SaveInKindGiftSummary, Description = EventSwaggerOperationDocs.InKindItem.SaveInKindGiftDescription)]
        public async Task<IActionResult> SaveInKindGift([FromQuery] int eventId, [FromQuery] int itemId, [FromBody] InKindGiftDTO input)
        {
            return ApiResultArgs(await service.AddInKindGiftAsync(eventId, itemId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit item form.
        /// Request Flow: Client API PUT -> InKindItemController.UpdateInKindItem() -> IInKindItemService.UpdateInKindItemAsync() -> Database.
        /// Validation Details: InKindItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.UpdateInKindItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The item.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such item of the event in the parish.</response>
        /// <response code="409">The name is used, the event is Completed or its module is switched off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateInKindItem)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.UpdateInKindItemSummary, Description = EventSwaggerOperationDocs.InKindItem.UpdateInKindItemDescription)]
        public async Task<IActionResult> UpdateInKindItem([FromQuery] int eventId, [FromQuery] int id, [FromBody] InKindItemDTO input)
        {
            return ApiResultArgs(await service.UpdateInKindItemAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Activates or deactivates an in-kind item.
        /// </summary>
        /// <remarks>
        /// Purpose: The activate / deactivate action of an item.
        /// Request Flow: Client API PUT -> InKindItemController.SetInKindItemActive() -> IInKindItemService.SetInKindItemActiveAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.SetInKindItemActiveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">True to activate, false to deactivate.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such item of the event in the parish.</response>
        /// <response code="409">The event is Completed or its module is switched off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetInKindItemActive)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.SetInKindItemActiveSummary, Description = EventSwaggerOperationDocs.InKindItem.SetInKindItemActiveDescription)]
        public async Task<IActionResult> SetInKindItemActive([FromQuery] int eventId, [FromQuery] int id, [FromQuery] bool isActive)
        {
            return ApiResultArgs(await service.SetInKindItemActiveAsync(eventId, id, isActive), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit gift form.
        /// Request Flow: Client API PUT -> InKindItemController.UpdateInKindGift() -> IInKindItemService.UpdateInKindGiftAsync() -> Database.
        /// Validation Details: InKindGiftDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.UpdateInKindGiftAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The gift.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such gift of the event in the parish.</response>
        /// <response code="409">The event is Completed or its module is switched off.</response>
        /// <response code="422">The date is in the future.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateInKindGift)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.UpdateInKindGiftSummary, Description = EventSwaggerOperationDocs.InKindItem.UpdateInKindGiftDescription)]
        public async Task<IActionResult> UpdateInKindGift([FromQuery] int eventId, [FromQuery] int id, [FromBody] InKindGiftDTO input)
        {
            return ApiResultArgs(await service.UpdateInKindGiftAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an in-kind item that has no gifts.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of an item.
        /// Request Flow: Client API DELETE -> InKindItemController.DeleteInKindItem() -> IInKindItemService.DeleteInKindItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.DeleteInKindItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such item of the event in the parish.</response>
        /// <response code="409">The item has gifts, the event is Completed or its module is switched off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteInKindItem)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.DeleteInKindItemSummary, Description = EventSwaggerOperationDocs.InKindItem.DeleteInKindItemDescription)]
        public async Task<IActionResult> DeleteInKindItem([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteInKindItemAsync(eventId, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a donor gift.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a gift.
        /// Request Flow: Client API DELETE -> InKindItemController.DeleteInKindGift() -> IInKindItemService.DeleteInKindGiftAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the In-Kind Gifts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInKindItemService.DeleteInKindGiftAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the In-Kind Gifts feature.</response>
        /// <response code="404">No such gift of the event in the parish.</response>
        /// <response code="409">The event is Completed or its module is switched off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteInKindGift)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.InKindItem.DeleteInKindGiftSummary, Description = EventSwaggerOperationDocs.InKindItem.DeleteInKindGiftDescription)]
        public async Task<IActionResult> DeleteInKindGift([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteInKindGiftAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
