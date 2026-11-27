namespace CatholicConnect.Parish.API.Controllers.StoreCatalog
{
    /// <summary>
    /// API controller for the Virtual Store as the members see it (menu Administration > Virtual Store, feature 117): the banner with the hours and contact, the published
    /// items with their quantity and status, the highlights, the category filter and the photos. Information only; nothing can be bought. Every action needs a signed-in
    /// user with Read Only or Read/Write on the feature (the Member among them); nothing is answered while the store is not enabled; the parish is the token's.
    /// Service Responsibility:
    /// - IStoreCatalogService returns ResultArgs; the procedure shows only published items of the categories in use and masks the quantity and the price as the store setting says.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.VirtualStore)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreCatalog.ControllerDescription)]
    public class StoreCatalogController(IStoreCatalogService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the store banner.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner of the member page: the store name, today's hours, the contact, the notice inside its days.
        /// Request Flow: Client API GET -> StoreCatalogController.GetCatalogBanner() -> IStoreCatalogService.GetCatalogBannerAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCatalogService.GetCatalogBannerAsync().
        /// Response Details: Standard ResultArgs holding StoreCatalogBannerResult (IsEnabled false while the store is off) with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The banner.</returns>
        /// <response code="200">The banner.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatalogBanner)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogBannerSummary, Description = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogBannerDescription)]
        public async Task<IActionResult> GetCatalogBanner()
        {
            return ApiResultArgs(await service.GetCatalogBannerAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the published items.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the member catalogue (server-side paging, search, sort, category and availability filters).
        /// Request Flow: Client API GET -> StoreCatalogController.GetCatalogItems() -> IStoreCatalogService.GetCatalogItemsAsync() -> Database.
        /// Validation Details: StoreCatalogQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCatalogService.GetCatalogItemsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreCatalogItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatalogItems)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogItemsSummary, Description = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogItemsDescription)]
        public async Task<IActionResult> GetCatalogItems([FromQuery] StoreCatalogQueryDTO query)
        {
            return ApiResultArgs(await service.GetCatalogItemsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one published item with its photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Details page.
        /// Request Flow: Client API GET -> StoreCatalogController.GetCatalogItem() -> IStoreCatalogService.GetCatalogItemAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCatalogService.GetCatalogItemAsync().
        /// Response Details: Standard ResultArgs holding StoreCatalogItemDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such published item in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatalogItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogItemSummary, Description = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogItemDescription)]
        public async Task<IActionResult> GetCatalogItem([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCatalogItemAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the featured items and the new arrivals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Featured and New Arrivals rows above the catalogue.
        /// Request Flow: Client API GET -> StoreCatalogController.GetCatalogHighlights() -> IStoreCatalogService.GetCatalogHighlightsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCatalogService.GetCatalogHighlightsAsync().
        /// Response Details: Standard ResultArgs holding StoreCatalogHighlightsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The two lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatalogHighlights)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogHighlightsSummary, Description = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogHighlightsDescription)]
        public async Task<IActionResult> GetCatalogHighlights()
        {
            return ApiResultArgs(await service.GetCatalogHighlightsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories that hold a published item.
        /// </summary>
        /// <remarks>
        /// Purpose: The category chips of the member catalogue.
        /// Request Flow: Client API GET -> StoreCatalogController.GetCatalogOptions() -> IStoreCatalogService.GetCatalogOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCatalogService.GetCatalogOptionsAsync().
        /// Response Details: Standard ResultArgs holding the categories (StoreCatalogCategoryResult) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories.</returns>
        /// <response code="200">The categories.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatalogOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogOptionsSummary, Description = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogOptionsDescription)]
        public async Task<IActionResult> GetCatalogOptions()
        {
            return ApiResultArgs(await service.GetCatalogOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one photo of a published item.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo; the browser never receives a file path.
        /// Request Flow: Client API GET -> StoreCatalogController.GetCatalogImage() -> IStoreCatalogService.GetCatalogImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCatalogService.GetCatalogImageAsync().
        /// Response Details: The image (image/jpeg or image/png) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such photo of a published item, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCatalogImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogImageSummary, Description = ParishSwaggerOperationDocs.StoreCatalog.GetCatalogImageDescription)]
        public async Task<IActionResult> GetCatalogImage([FromQuery] int itemId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetCatalogImageAsync(itemId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
