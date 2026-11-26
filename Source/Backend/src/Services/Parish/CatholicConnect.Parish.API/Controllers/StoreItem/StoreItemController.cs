namespace CatholicConnect.Parish.API.Controllers.StoreItem
{
    /// <summary>
    /// API controller for the Virtual Store items of the Parish microservice (menu Administration > Virtual Store, Items tab, feature 117): the staff list with its filters, the
    /// item form with its photos and history, the publish status, the quantity (one item and the grid), the text of the Announce button, the print and the export. Every
    /// action needs a signed-in user with Read/Write on the feature (the staff of the parish, the notes for the office are theirs); the parish and the user are the token's.
    /// Service Responsibility:
    /// - IStoreItemService applies the business rules, checks and stores the photos and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.VirtualStore, WriteRequired = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreItem.ControllerDescription)]
    public class StoreItemController(IStoreItemService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Virtual Store items of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Items tab (server-side paging, search, sort and the category, availability, publish status, featured and stale filters).
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItems() -> IStoreItemService.GetStoreItemsAsync() -> Database.
        /// Validation Details: StoreItemQueryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreItemListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItems)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemsSummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemsDescription)]
        public async Task<IActionResult> GetStoreItems([FromQuery] StoreItemQueryDTO query)
        {
            return ApiResultArgs(await service.GetStoreItemsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one Virtual Store item with its photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The item form and the staff view.
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItem() -> IStoreItemService.GetStoreItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemAsync().
        /// Response Details: Standard ResultArgs holding StoreItemResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemSummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemDescription)]
        public async Task<IActionResult> GetStoreItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStoreItemAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the item form and the filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category, Unit, Publish Status and Availability selects.
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItemOptions() -> IStoreItemService.GetStoreItemOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemOptionsAsync().
        /// Response Details: Standard ResultArgs holding StoreItemOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItemOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemOptionsSummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemOptionsDescription)]
        public async Task<IActionResult> GetStoreItemOptions()
        {
            return ApiResultArgs(await service.GetStoreItemOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the figures of the Virtual Store dashboard.
        /// </summary>
        /// <remarks>
        /// Purpose: The Virtual Store tab: the six count cards, Items by Availability, Items by Category and Recently Updated Items.
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItemOverview() -> IStoreItemService.GetStoreItemOverviewAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemOverviewAsync().
        /// Response Details: Standard ResultArgs holding StoreOverviewResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The dashboard figures.</returns>
        /// <response code="200">The figures.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItemOverview)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemOverviewSummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemOverviewDescription)]
        public async Task<IActionResult> GetStoreItemOverview()
        {
            return ApiResultArgs(await service.GetStoreItemOverviewAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one photo of a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo to the staff; the browser never receives a file path.
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItemImage() -> IStoreItemService.GetStoreItemImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemImageAsync().
        /// Response Details: The image (image/jpeg or image/png) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such photo of an item of the parish, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItemImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemImageSummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemImageDescription)]
        public async Task<IActionResult> GetStoreItemImage([FromQuery] int itemId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetStoreItemImageAsync(itemId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the last 20 changes of a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: The History panel of the item form.
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItemHistory() -> IStoreItemService.GetStoreItemHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemHistoryAsync().
        /// Response Details: Standard ResultArgs holding the changes (StoreItemHistoryResult) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The changes, the latest first.</returns>
        /// <response code="200">The changes.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItemHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemHistorySummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemHistoryDescription)]
        public async Task<IActionResult> GetStoreItemHistory([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStoreItemHistoryAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the text and the photo for an announcement about a published item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Announce button of an item: the page opens the existing announcement form with this text; nothing is saved here.
        /// Request Flow: Client API GET -> StoreItemController.GetStoreItemAnnouncement() -> IStoreItemService.GetStoreItemAnnouncementAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.GetStoreItemAnnouncementAsync().
        /// Response Details: Standard ResultArgs holding StoreItemAnnouncementResult with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The announcement text.</returns>
        /// <response code="200">The text.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item in the parish.</response>
        /// <response code="409">The item is not published.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreItemAnnouncement)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.GetStoreItemAnnouncementSummary, Description = ParishSwaggerOperationDocs.StoreItem.GetStoreItemAnnouncementDescription)]
        public async Task<IActionResult> GetStoreItemAnnouncement([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStoreItemAnnouncementAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Virtual Store items that match the filters, ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Items tab.
        /// Request Flow: Client API GET -> StoreItemController.PrintStoreItems() -> IStoreItemService.PrintStoreItemsAsync() -> Database.
        /// Validation Details: StoreItemQueryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.PrintStoreItemsAsync().
        /// Response Details: Standard ResultArgs holding a ReportPrintResult of StoreItemListResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The print data.</returns>
        /// <response code="200">The print data.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">Too many rows to print.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.PrintStoreItems)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.PrintStoreItemsSummary, Description = ParishSwaggerOperationDocs.StoreItem.PrintStoreItemsDescription)]
        public async Task<IActionResult> PrintStoreItems([FromQuery] StoreItemQueryDTO query)
        {
            return ApiResultArgs(await service.PrintStoreItemsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the Virtual Store items that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Items tab.
        /// Request Flow: Client API GET -> StoreItemController.ExportStoreItems() -> IStoreItemService.ExportStoreItemsAsync() -> Database.
        /// Validation Details: StoreItemQueryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.ExportStoreItemsAsync().
        /// Response Details: The .xlsx file with status 200, or the ResultArgs envelope with 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The workbook.</returns>
        /// <response code="200">The workbook.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="422">Too many rows to export.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportStoreItems)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.ExportStoreItemsSummary, Description = ParishSwaggerOperationDocs.StoreItem.ExportStoreItemsDescription)]
        public async Task<IActionResult> ExportStoreItems([FromQuery] StoreItemQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportStoreItemsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form ("Save" as a Draft, "Save And Publish" as Published).
        /// Request Flow: Client API POST -> StoreItemController.SaveStoreItem() -> IStoreItemService.AddStoreItemAsync() -> Database.
        /// Validation Details: StoreItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.AddStoreItemAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The name exists in the category, or the code in the parish.</response>
        /// <response code="422">The category is not in use, or the unit or the quantity is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStoreItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.SaveStoreItemSummary, Description = ParishSwaggerOperationDocs.StoreItem.SaveStoreItemDescription)]
        public async Task<IActionResult> SaveStoreItem([FromBody] StoreItemDTO input)
        {
            return ApiResultArgs(await service.AddStoreItemAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a photo to a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of an item.
        /// Request Flow: Client API POST (multipart) -> StoreItemController.SaveStoreItemImage() -> IStoreItemService.AddStoreItemImageAsync() -> File folder and Database.
        /// Validation Details: StoreItemImageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.AddStoreItemImageAsync().
        /// Response Details: Standard ResultArgs holding the new photo id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The item and the photo.</param>
        /// <returns>The outcome and the new photo identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid: no photo, too large, or not a JPEG or PNG extension.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Not a live item of the parish.</response>
        /// <response code="409">The item already has five photos.</response>
        /// <response code="422">The photo is not a JPEG or PNG image by its content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStoreItemImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.SaveStoreItemImageSummary, Description = ParishSwaggerOperationDocs.StoreItem.SaveStoreItemImageDescription)]
        public async Task<IActionResult> SaveStoreItemImage([FromForm] StoreItemImageDTO input)
        {
            return ApiResultArgs(await service.AddStoreItemImageAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> StoreItemController.UpdateStoreItem() -> IStoreItemService.UpdateStoreItemAsync() -> Database.
        /// Validation Details: StoreItemUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.UpdateStoreItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the row version.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item in the parish.</response>
        /// <response code="409">The name or the code exists, someone else changed the item, or it is archived.</response>
        /// <response code="422">The category is not in use, or the unit or the quantity is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemSummary, Description = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemDescription)]
        public async Task<IActionResult> UpdateStoreItem([FromBody] StoreItemUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreItemAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Publishes, unpublishes, archives, restores, features or unfeatures one or many items.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish, Unpublish, Archive, Restore and Feature actions of the Items tab, for one item or the ticked items.
        /// Request Flow: Client API PUT -> StoreItemController.UpdateStoreItemStatus() -> IStoreItemService.UpdateStoreItemStatusAsync() -> Database.
        /// Validation Details: StoreItemStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.UpdateStoreItemStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The items and the operation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The one item is not a live item of the parish.</response>
        /// <response code="409">The one item is in the wrong state for the operation.</response>
        /// <response code="422">No selected item could be changed, or the category is not in use.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreItemStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemStatusSummary, Description = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemStatusDescription)]
        public async Task<IActionResult> UpdateStoreItemStatus([FromBody] StoreItemStatusDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreItemStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets or adjusts the quantity of a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Update Quantity box of the Items tab.
        /// Request Flow: Client API PUT -> StoreItemController.UpdateStoreItemQuantity() -> IStoreItemService.UpdateStoreItemQuantityAsync() -> Database.
        /// Validation Details: StoreItemQuantityDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.UpdateStoreItemQuantityAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The item, the quantity and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item in the parish.</response>
        /// <response code="409">The item is archived.</response>
        /// <response code="422">The quantity would leave 0 to 99,999.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreItemQuantity)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemQuantitySummary, Description = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemQuantityDescription)]
        public async Task<IActionResult> UpdateStoreItemQuantity([FromBody] StoreItemQuantityDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreItemQuantityAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the quantity of many Virtual Store items at once.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the quantity grid.
        /// Request Flow: Client API PUT -> StoreItemController.UpdateStoreItemQuantities() -> IStoreItemService.UpdateStoreItemQuantitiesAsync() -> Database.
        /// Validation Details: StoreItemQuantitiesDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.UpdateStoreItemQuantitiesAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The rows and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">No item changed, or a quantity is outside 0 to 99,999.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreItemQuantities)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemQuantitiesSummary, Description = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemQuantitiesDescription)]
        public async Task<IActionResult> UpdateStoreItemQuantities([FromBody] StoreItemQuantitiesDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreItemQuantitiesAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Makes a photo the main photo of a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Make Main" action of the photos of an item.
        /// Request Flow: Client API PUT -> StoreItemController.UpdateStoreItemMainImage() -> IStoreItemService.UpdateStoreItemMainImageAsync() -> Database.
        /// Validation Details: StoreItemMainImageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.UpdateStoreItemMainImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The item and the photo.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such photo of an item of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreItemMainImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemMainImageSummary, Description = ParishSwaggerOperationDocs.StoreItem.UpdateStoreItemMainImageDescription)]
        public async Task<IActionResult> UpdateStoreItemMainImage([FromBody] StoreItemMainImageDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreItemMainImageAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Virtual Store item that is a Draft and was never published.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Items tab, for a Draft only.
        /// Request Flow: Client API DELETE -> StoreItemController.DeleteStoreItem() -> IStoreItemService.DeleteStoreItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.DeleteStoreItemAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such item in the parish.</response>
        /// <response code="409">The item is not a Draft that was never published; archive it instead.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteStoreItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.DeleteStoreItemSummary, Description = ParishSwaggerOperationDocs.StoreItem.DeleteStoreItemDescription)]
        public async Task<IActionResult> DeleteStoreItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteStoreItemAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes a photo of a Virtual Store item.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a photo.
        /// Request Flow: Client API DELETE -> StoreItemController.DeleteStoreItemImage() -> IStoreItemService.RemoveStoreItemImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreItemService.RemoveStoreItemImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such photo of an item of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteStoreItemImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreItem.DeleteStoreItemImageSummary, Description = ParishSwaggerOperationDocs.StoreItem.DeleteStoreItemImageDescription)]
        public async Task<IActionResult> DeleteStoreItemImage([FromQuery] int itemId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.RemoveStoreItemImageAsync(itemId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
