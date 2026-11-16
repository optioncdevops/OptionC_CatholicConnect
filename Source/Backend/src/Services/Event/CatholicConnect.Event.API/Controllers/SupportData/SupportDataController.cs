namespace CatholicConnect.Event.API.Controllers.SupportData
{
    /// <summary>
    /// API controller for the support data pages of the Event microservice: the Location, Category, Event Type, Status, Offer Type, Payment Type, Task
    /// Category and Ticket Type lists of the signed-in user's parish, and the read-only Country and State lists. Every action needs a signed-in user with
    /// the right on the feature of the list (the node's page, or the Countries or States page): Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISupportDataService applies the business rules and returns ResultArgs; the parish, the creator and the updater are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.SupportData.ControllerDescription)]
    public class SupportDataController(ISupportDataService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the selected list (server-side paging, search and sort); the default set of the list is copied on its first use.
        /// Request Flow: Client API GET -> SupportDataController.GetSupportData() -> ISupportDataService.GetSupportDataListAsync() -> Database.
        /// Validation Details: SupportDataQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature of the node.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetSupportDataListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SupportDataResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature of the node.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [NodeFeatureAccess]
        [ActionName(ApiActionName.Event.GetSupportData)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.GetSupportDataSummary, Description = EventSwaggerOperationDocs.SupportData.GetSupportDataDescription)]
        public async Task<IActionResult> GetSupportData([FromQuery] SupportDataQueryDTO query)
        {
            return ApiResultArgs(await service.GetSupportDataListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> SupportDataController.GetSupportDataById() -> ISupportDataService.GetSupportDataByIdAsync() -> Database.
        /// Validation Details: SupportDataKeyDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature of the node.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetSupportDataByIdAsync().
        /// Response Details: Standard ResultArgs holding a SupportDataEditResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The row.</returns>
        /// <response code="200">The row.</response>
        /// <response code="400">The node or identifier is invalid.</response>
        /// <response code="403">No right on the feature of the node.</response>
        /// <response code="404">No such row in the node of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [NodeFeatureAccess]
        [ActionName(ApiActionName.Event.GetSupportDataById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.GetSupportDataByIdSummary, Description = EventSwaggerOperationDocs.SupportData.GetSupportDataByIdDescription)]
        public async Task<IActionResult> GetSupportDataById([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.GetSupportDataByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the global country list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Countries grid (read only).
        /// Request Flow: Client API GET -> SupportDataController.GetCountries() -> ISupportDataService.GetCountryListAsync() -> Database.
        /// Validation Details: CountryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Countries feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetCountryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CountryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Countries feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(EventFeature.Countries)]
        [ActionName(ApiActionName.Event.GetCountries)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.GetCountriesSummary, Description = EventSwaggerOperationDocs.SupportData.GetCountriesDescription)]
        public async Task<IActionResult> GetCountries([FromQuery] CountryQueryDTO query)
        {
            return ApiResultArgs(await service.GetCountryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the global state list, optionally of one country.
        /// </summary>
        /// <remarks>
        /// Purpose: The States grid (read only) and its country filter.
        /// Request Flow: Client API GET -> SupportDataController.GetStates() -> ISupportDataService.GetStateListAsync() -> Database.
        /// Validation Details: StateQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the States feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetStateListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StateResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The country filter, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the States feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(EventFeature.States)]
        [ActionName(ApiActionName.Event.GetStates)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.GetStatesSummary, Description = EventSwaggerOperationDocs.SupportData.GetStatesDescription)]
        public async Task<IActionResult> GetStates([FromQuery] StateQueryDTO query)
        {
            return ApiResultArgs(await service.GetStateListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> Database.
        /// Validation Details: SupportDataDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature of the node.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.AddSupportDataAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The node and the name.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature of the node.</response>
        /// <response code="409">The name already exists in the list of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [NodeFeatureAccess]
        [ActionName(ApiActionName.Event.SaveSupportData)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.SaveSupportDataSummary, Description = EventSwaggerOperationDocs.SupportData.SaveSupportDataDescription)]
        public async Task<IActionResult> SaveSupportData([FromBody] SupportDataDTO input)
        {
            return ApiResultArgs(await service.AddSupportDataAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> SupportDataController.UpdateSupportData() -> ISupportDataService.UpdateSupportDataAsync() -> Database.
        /// Validation Details: SupportDataDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature of the node.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.UpdateSupportDataAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The identifier of the row to rename (query string).</param>
        /// <param name="input">The node and the new name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature of the node.</response>
        /// <response code="404">No such row in the node of the parish.</response>
        /// <response code="409">The name already exists in the list of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [NodeFeatureAccess]
        [ActionName(ApiActionName.Event.UpdateSupportData)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.UpdateSupportDataSummary, Description = EventSwaggerOperationDocs.SupportData.UpdateSupportDataDescription)]
        public async Task<IActionResult> UpdateSupportData([FromQuery] int id, [FromBody] SupportDataDTO input)
        {
            return ApiResultArgs(await service.UpdateSupportDataAsync(id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> SupportDataController.DeleteSupportData() -> ISupportDataService.DeleteSupportDataAsync() -> Database.
        /// Validation Details: SupportDataKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature of the node.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.DeleteSupportDataAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The node or identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature of the node.</response>
        /// <response code="404">No such row in the node of the parish.</response>
        /// <response code="409">The row is in use.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [NodeFeatureAccess]
        [ActionName(ApiActionName.Event.DeleteSupportData)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.SupportData.DeleteSupportDataSummary, Description = EventSwaggerOperationDocs.SupportData.DeleteSupportDataDescription)]
        public async Task<IActionResult> DeleteSupportData([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteSupportDataAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
