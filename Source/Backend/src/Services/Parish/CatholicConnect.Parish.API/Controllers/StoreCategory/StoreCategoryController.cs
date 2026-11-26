namespace CatholicConnect.Parish.API.Controllers.StoreCategory
{
    /// <summary>
    /// API controller for the Virtual Store categories of the Parish microservice (menu Administration > Virtual Store, Categories tab, feature 117): the list, one category
    /// and the options for the staff, and the add, update and delete of a category. Every action needs a signed-in user with Read/Write on the feature (the staff of the
    /// parish); the parish and the user are the token's.
    /// Service Responsibility:
    /// - IStoreCategoryService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.VirtualStore, WriteRequired = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreCategory.ControllerDescription)]
    public class StoreCategoryController(IStoreCategoryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Virtual Store categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Categories tab (server-side paging, search, sort).
        /// Request Flow: Client API GET -> StoreCategoryController.GetStoreCategories() -> IStoreCategoryService.GetStoreCategoriesAsync() -> Database.
        /// Validation Details: StoreCategoryQueryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCategoryService.GetStoreCategoriesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreCategoryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreCategories)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCategory.GetStoreCategoriesSummary, Description = ParishSwaggerOperationDocs.StoreCategory.GetStoreCategoriesDescription)]
        public async Task<IActionResult> GetStoreCategories([FromQuery] StoreCategoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetStoreCategoriesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one Virtual Store category with the number of its items.
        /// </summary>
        /// <remarks>
        /// Purpose: The category form.
        /// Request Flow: Client API GET -> StoreCategoryController.GetStoreCategory() -> IStoreCategoryService.GetStoreCategoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCategoryService.GetStoreCategoryAsync().
        /// Response Details: Standard ResultArgs holding StoreCategoryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The category.</returns>
        /// <response code="200">The category.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such category in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCategory.GetStoreCategorySummary, Description = ParishSwaggerOperationDocs.StoreCategory.GetStoreCategoryDescription)]
        public async Task<IActionResult> GetStoreCategory([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStoreCategoryAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Virtual Store categories in use.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the item form.
        /// Request Flow: Client API GET -> StoreCategoryController.GetStoreCategoryOptions() -> IStoreCategoryService.GetStoreCategoryOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCategoryService.GetStoreCategoryOptionsAsync().
        /// Response Details: Standard ResultArgs holding the categories (LookupResult) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories in use.</returns>
        /// <response code="200">The categories.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreCategoryOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCategory.GetStoreCategoryOptionsSummary, Description = ParishSwaggerOperationDocs.StoreCategory.GetStoreCategoryOptionsDescription)]
        public async Task<IActionResult> GetStoreCategoryOptions()
        {
            return ApiResultArgs(await service.GetStoreCategoryOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a Virtual Store category.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> StoreCategoryController.SaveStoreCategory() -> IStoreCategoryService.AddStoreCategoryAsync() -> Database.
        /// Validation Details: StoreCategoryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCategoryService.AddStoreCategoryAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStoreCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCategory.SaveStoreCategorySummary, Description = ParishSwaggerOperationDocs.StoreCategory.SaveStoreCategoryDescription)]
        public async Task<IActionResult> SaveStoreCategory([FromBody] StoreCategoryDTO input)
        {
            return ApiResultArgs(await service.AddStoreCategoryAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Virtual Store category.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> StoreCategoryController.UpdateStoreCategory() -> IStoreCategoryService.UpdateStoreCategoryAsync() -> Database.
        /// Validation Details: StoreCategoryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCategoryService.UpdateStoreCategoryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such category in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCategory.UpdateStoreCategorySummary, Description = ParishSwaggerOperationDocs.StoreCategory.UpdateStoreCategoryDescription)]
        public async Task<IActionResult> UpdateStoreCategory([FromBody] StoreCategoryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreCategoryAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Virtual Store category that holds no item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Categories tab.
        /// Request Flow: Client API DELETE -> StoreCategoryController.DeleteStoreCategory() -> IStoreCategoryService.DeleteStoreCategoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreCategoryService.DeleteStoreCategoryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The category identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such category in the parish.</response>
        /// <response code="409">The category still holds items.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteStoreCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreCategory.DeleteStoreCategorySummary, Description = ParishSwaggerOperationDocs.StoreCategory.DeleteStoreCategoryDescription)]
        public async Task<IActionResult> DeleteStoreCategory([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteStoreCategoryAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
