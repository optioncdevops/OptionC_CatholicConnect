namespace CatholicConnect.ParishAcutis.API.Controllers.SupportData
{
    /// <summary>
    /// API controller for the Data Acquisition screen of the ParishAcutis microservice (menu feature "Data Acquisition"): the Diocese Role, Parish Role,
    /// Country and State lists. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISupportDataService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.DataAcquisition)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.SupportData.ControllerDescription)]
    public class SupportDataController(ISupportDataService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the selected node (server-side paging, search and sort); the State node can be filtered by country.
        /// Request Flow: Client API GET -> SupportDataController.GetSupportData() -> ISupportDataService.GetSupportDataListAsync() -> Database.
        /// Validation Details: SupportDataQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetSupportDataListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SupportDataResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetSupportData)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.SupportData.GetSupportDataSummary, Description = ParishAcutisSwaggerOperationDocs.SupportData.GetSupportDataDescription)]
        public async Task<IActionResult> GetSupportData([FromQuery] SupportDataQueryDTO query)
        {
            return ApiResultArgs(await service.GetSupportDataListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit modal.
        /// Request Flow: Client API GET -> SupportDataController.GetSupportDataById() -> ISupportDataService.GetSupportDataByIdAsync() -> Database.
        /// Validation Details: SupportDataKeyDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetSupportDataByIdAsync().
        /// Response Details: Standard ResultArgs holding a SupportDataResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The row.</returns>
        /// <response code="200">The row.</response>
        /// <response code="400">The node or identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such row in the node.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetSupportDataById)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.SupportData.GetSupportDataByIdSummary, Description = ParishAcutisSwaggerOperationDocs.SupportData.GetSupportDataByIdDescription)]
        public async Task<IActionResult> GetSupportDataById([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.GetSupportDataByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the countries of the State modal select.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country select of the State modal and the country filter of the State list.
        /// Request Flow: Client API GET -> SupportDataController.GetCountryOptions() -> ISupportDataService.GetCountryOptionListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetCountryOptionListAsync().
        /// Response Details: Standard ResultArgs holding a list of SupportDataBaseResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The countries.</returns>
        /// <response code="200">The countries.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCountryOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.SupportData.GetCountryOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.SupportData.GetCountryOptionsDescription)]
        public async Task<IActionResult> GetCountryOptions()
        {
            return ApiResultArgs(await service.GetCountryOptionListAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add modal.
        /// Request Flow: Client API POST -> SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> Database.
        /// Validation Details: SupportDataDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.AddSupportDataAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The node, the name and, for a state, the country.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name already exists in the node.</response>
        /// <response code="422">The country of the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveSupportData)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.SupportData.SaveSupportDataSummary, Description = ParishAcutisSwaggerOperationDocs.SupportData.SaveSupportDataDescription)]
        public async Task<IActionResult> SaveSupportData([FromBody] SupportDataDTO input)
        {
            return ApiResultArgs(await service.AddSupportDataAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit modal.
        /// Request Flow: Client API PUT -> SupportDataController.UpdateSupportData() -> ISupportDataService.UpdateSupportDataAsync() -> Database.
        /// Validation Details: SupportDataUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.UpdateSupportDataAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The node, the identifier, the new name and, for a state, the country.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the row is a system role.</response>
        /// <response code="404">No such row in the node.</response>
        /// <response code="409">The name already exists in the node, or a state in use would move to another country.</response>
        /// <response code="422">The role belongs to another role type, or the country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateSupportData)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.SupportData.UpdateSupportDataSummary, Description = ParishAcutisSwaggerOperationDocs.SupportData.UpdateSupportDataDescription)]
        public async Task<IActionResult> UpdateSupportData([FromBody] SupportDataUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateSupportDataAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> SupportDataController.DeleteSupportData() -> ISupportDataService.DeleteSupportDataAsync() -> Database.
        /// Validation Details: SupportDataKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.DeleteSupportDataAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The node or identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the row is a system role.</response>
        /// <response code="404">No such row in the node.</response>
        /// <response code="409">The row is in use.</response>
        /// <response code="422">The role belongs to another role type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteSupportData)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.SupportData.DeleteSupportDataSummary, Description = ParishAcutisSwaggerOperationDocs.SupportData.DeleteSupportDataDescription)]
        public async Task<IActionResult> DeleteSupportData([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteSupportDataAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
