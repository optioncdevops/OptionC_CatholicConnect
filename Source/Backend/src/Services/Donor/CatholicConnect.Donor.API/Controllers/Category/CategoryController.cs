namespace CatholicConnect.Donor.API.Controllers.Category
{
    /// <summary>
    /// API controller for the charitable organisation donation categories of the Admin's organisation (legacy GetOrgdonationpurpose,
    /// D-A.25): list with the global category and the status, add, rename (Active or Inactive), activate or deactivate, delete and the picker of the donation screens. Admin only; the organisation is always
    /// the one of the token and the role is re-checked on the server by DonorRoleAccessFilter. The global category and another organisation's
    /// categories answer 404 on a change.
    /// Service Responsibility:
    /// - ICategoryService runs the category procedure and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Category.ControllerDescription)]
    public class CategoryController(ICategoryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's and the global categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Charitable Organization Donation list.
        /// Request Flow: Client API GET -> CategoryController.GetList() -> ICategoryService.GetListAsync() -> Database.
        /// Validation Details: CategoryQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CategoryResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (anywhere in the name), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.GetListSummary, Description = DonorSwaggerOperationDocs.Category.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] CategoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one category of the organisation or the global one.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit load.
        /// Request Flow: Client API GET -> CategoryController.GetById() -> ICategoryService.GetByIdAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a CategoryResult with status 200, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>The category.</returns>
        /// <response code="200">The category.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The category is unknown, deleted or of another organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetById)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.GetByIdSummary, Description = DonorSwaggerOperationDocs.Category.GetByIdDescription)]
        public async Task<IActionResult> GetById([FromQuery] int categoryId)
        {
            return ApiResultArgs(await service.GetByIdAsync(categoryId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the organisation's and the global categories that are not deleted.
        /// </summary>
        /// <remarks>
        /// Purpose: The category selects of the donation screens.
        /// Request Flow: Client API GET -> CategoryController.GetPicker() -> ICategoryService.GetPickerAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.GetPickerAsync().
        /// Response Details: Standard ResultArgs holding a list of CategoryPickerResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The categories.</returns>
        /// <response code="200">The categories.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetPicker)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.GetPickerSummary, Description = DonorSwaggerOperationDocs.Category.GetPickerDescription)]
        public async Task<IActionResult> GetPicker()
        {
            return ApiResultArgs(await service.GetPickerAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Category.
        /// Request Flow: Client API POST -> CategoryController.Create() -> ICategoryService.CreateAsync() -> Database.
        /// Validation Details: CategoryCreateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.CreateAsync().
        /// Response Details: Standard ResultArgs holding { outcome, categoryId } with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The category was created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="409">A not-deleted category of the organisation or the global one has the name.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Create)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.CreateSummary, Description = DonorSwaggerOperationDocs.Category.CreateDescription)]
        public async Task<IActionResult> Create([FromBody] CategoryCreateDTO input)
        {
            return ApiResultArgs(await service.CreateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Category.
        /// Request Flow: Client API PUT -> CategoryController.Update() -> ICategoryService.UpdateAsync() -> Database.
        /// Validation Details: CategoryUpdateDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The category and its name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The category is the global one, another organisation's, unknown or deleted.</response>
        /// <response code="409">Another not-deleted category of the organisation or the global one has the name.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.Update)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.UpdateSummary, Description = DonorSwaggerOperationDocs.Category.UpdateDescription)]
        public async Task<IActionResult> Update([FromBody] CategoryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Activates or deactivates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate in the action column of Charitable Organization Donation.
        /// Request Flow: Client API PUT -> CategoryController.ChangeStatus() -> ICategoryService.ChangeStatusAsync() -> Database.
        /// Validation Details: CategoryStatusDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.ChangeStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The category and its new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Activated or Deactivated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The category is the global one, another organisation's, unknown or deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.ChangeStatus)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.ChangeStatusSummary, Description = DonorSwaggerOperationDocs.Category.ChangeStatusDescription)]
        public async Task<IActionResult> ChangeStatus([FromBody] CategoryStatusDTO input)
        {
            return ApiResultArgs(await service.ChangeStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a category of the organisation (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete Category (separate from Activate / Deactivate; a deleted category leaves the page).
        /// Request Flow: Client API DELETE -> CategoryController.Delete() -> ICategoryService.DeleteAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICategoryService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The category is the global one, another organisation's, unknown or already deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.Delete)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Category.DeleteSummary, Description = DonorSwaggerOperationDocs.Category.DeleteDescription)]
        public async Task<IActionResult> Delete([FromQuery] int categoryId)
        {
            return ApiResultArgs(await service.DeleteAsync(categoryId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
