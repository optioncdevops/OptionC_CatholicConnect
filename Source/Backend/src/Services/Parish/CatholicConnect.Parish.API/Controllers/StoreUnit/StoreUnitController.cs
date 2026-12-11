namespace CatholicConnect.Parish.API.Controllers.StoreUnit
{
    /// <summary>
    /// API controller for the Virtual Store units of the Parish microservice (menu Master, Unit tab): the list and one unit, and the add, update and delete of a unit of the parish.
    /// The system units are listed with the parish's own and are read only. Every action needs a signed-in user with Read/Write on the Virtual Store (feature 117); the parish
    /// and the user are the token's.
    /// Service Responsibility:
    /// - IStoreUnitService applies the business rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.VirtualStore, WriteRequired = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StoreUnit.ControllerDescription)]
    public class StoreUnitController(IStoreUnitService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Virtual Store units visible to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Unit tab of the Master page (server-side paging, search, sort).
        /// Request Flow: Client API GET -> StoreUnitController.GetStoreUnits() -> IStoreUnitService.GetStoreUnitsAsync() -> Database.
        /// Validation Details: StoreUnitQueryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreUnitService.GetStoreUnitsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StoreUnitResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreUnits)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreUnit.GetStoreUnitsSummary, Description = ParishSwaggerOperationDocs.StoreUnit.GetStoreUnitsDescription)]
        public async Task<IActionResult> GetStoreUnits([FromQuery] StoreUnitQueryDTO query)
        {
            return ApiResultArgs(await service.GetStoreUnitsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one Virtual Store unit with the number of items that use it.
        /// </summary>
        /// <remarks>
        /// Purpose: The unit form.
        /// Request Flow: Client API GET -> StoreUnitController.GetStoreUnit() -> IStoreUnitService.GetStoreUnitAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreUnitService.GetStoreUnitAsync().
        /// Response Details: Standard ResultArgs holding StoreUnitResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The unit identifier.</param>
        /// <returns>The unit.</returns>
        /// <response code="200">The unit.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such unit for the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStoreUnit)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreUnit.GetStoreUnitSummary, Description = ParishSwaggerOperationDocs.StoreUnit.GetStoreUnitDescription)]
        public async Task<IActionResult> GetStoreUnit([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetStoreUnitAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a Virtual Store unit to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> StoreUnitController.SaveStoreUnit() -> IStoreUnitService.AddStoreUnitAsync() -> Database.
        /// Validation Details: StoreUnitDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreUnitService.AddStoreUnitAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The name is used by a system unit or a unit of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveStoreUnit)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreUnit.SaveStoreUnitSummary, Description = ParishSwaggerOperationDocs.StoreUnit.SaveStoreUnitDescription)]
        public async Task<IActionResult> SaveStoreUnit([FromBody] StoreUnitDTO input)
        {
            return ApiResultArgs(await service.AddStoreUnitAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Virtual Store unit of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> StoreUnitController.UpdateStoreUnit() -> IStoreUnitService.UpdateStoreUnitAsync() -> Database.
        /// Validation Details: StoreUnitUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreUnitService.UpdateStoreUnitAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such unit for the parish.</response>
        /// <response code="409">The name exists, items use the unit, or it is a system unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateStoreUnit)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreUnit.UpdateStoreUnitSummary, Description = ParishSwaggerOperationDocs.StoreUnit.UpdateStoreUnitDescription)]
        public async Task<IActionResult> UpdateStoreUnit([FromBody] StoreUnitUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateStoreUnitAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Virtual Store unit of the parish that no item uses.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Unit tab.
        /// Request Flow: Client API DELETE -> StoreUnitController.DeleteStoreUnit() -> IStoreUnitService.DeleteStoreUnitAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStoreUnitService.DeleteStoreUnitAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The unit identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such unit for the parish.</response>
        /// <response code="409">Items use the unit, or it is a system unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteStoreUnit)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StoreUnit.DeleteStoreUnitSummary, Description = ParishSwaggerOperationDocs.StoreUnit.DeleteStoreUnitDescription)]
        public async Task<IActionResult> DeleteStoreUnit([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteStoreUnitAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
