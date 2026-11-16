namespace CatholicConnect.Diocese.API.Controllers.SupportData
{
    /// <summary>
    /// API controller for the Data Acquisition page of the Diocese microservice (menu feature "Data Acquisition"): the roles of the signed-in user's diocese (editable) and the
    /// designations, education levels, programs and ministries roles shared by every diocese (read only). Every action needs a signed-in user with the right on the feature:
    /// Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISupportDataService applies the business rules and returns ResultArgs; the diocese, the creator and the updater are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.DataAcquisition)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.SupportData.ControllerDescription)]
    public class SupportDataController(ISupportDataService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of one Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the selected node (server-side paging, search and sort).
        /// Request Flow: Client API GET -> SupportDataController.GetSupportData() -> ISupportDataService.GetSupportDataListAsync() -> Database.
        /// Validation Details: SupportDataQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetSupportDataListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SupportDataResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The node and the paging, search and sort values.</param>
        /// <returns>The page of rows.</returns>
        /// <response code="200">The page of rows.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSupportData)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.SupportData.GetSupportDataSummary, Description = DioceseSwaggerOperationDocs.SupportData.GetSupportDataDescription)]
        public async Task<IActionResult> GetSupportData([FromQuery] SupportDataQueryDTO query)
        {
            return ApiResultArgs(await service.GetSupportDataListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a role.
        /// Request Flow: Client API GET -> SupportDataController.GetSupportDataById() -> ISupportDataService.GetSupportDataByIdAsync() -> Database.
        /// Validation Details: SupportDataKeyDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetSupportDataByIdAsync().
        /// Response Details: Standard ResultArgs holding a SupportDataEditResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The node and the row.</param>
        /// <returns>The row.</returns>
        /// <response code="200">The row.</response>
        /// <response code="400">The key is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such row in the node of the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSupportDataById)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.SupportData.GetSupportDataByIdSummary, Description = DioceseSwaggerOperationDocs.SupportData.GetSupportDataByIdDescription)]
        public async Task<IActionResult> GetSupportDataById([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.GetSupportDataByIdAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add button of the User Role list.
        /// Request Flow: Client API POST -> SupportDataController.SaveSupportData() -> ISupportDataService.AddSupportDataAsync() -> Database.
        /// Validation Details: SupportDataDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.AddSupportDataAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The node and the name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the list is a read only global list.</response>
        /// <response code="409">The name already exists among the diocese's roles or the global roles.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveSupportData)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.SupportData.SaveSupportDataSummary, Description = DioceseSwaggerOperationDocs.SupportData.SaveSupportDataDescription)]
        public async Task<IActionResult> SaveSupportData([FromBody] SupportDataDTO input)
        {
            return ApiResultArgs(await service.AddSupportDataAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of the User Role list.
        /// Request Flow: Client API PUT -> SupportDataController.UpdateSupportData() -> ISupportDataService.UpdateSupportDataAsync() -> Database.
        /// Validation Details: SupportDataUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.UpdateSupportDataAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The node, the identifier and the new name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, a read only global list, or a global role.</response>
        /// <response code="404">No such role in the diocese.</response>
        /// <response code="409">The name already exists among the diocese's roles or the global roles.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateSupportData)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.SupportData.UpdateSupportDataSummary, Description = DioceseSwaggerOperationDocs.SupportData.UpdateSupportDataDescription)]
        public async Task<IActionResult> UpdateSupportData([FromBody] SupportDataUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateSupportDataAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the User Role list.
        /// Request Flow: Client API DELETE -> SupportDataController.DeleteSupportData() -> ISupportDataService.DeleteSupportDataAsync() -> Database.
        /// Validation Details: SupportDataKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.DeleteSupportDataAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="key">The node and the row.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The key is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, a read only global list, or a global role.</response>
        /// <response code="404">No such role in the diocese.</response>
        /// <response code="409">A live account holds the role.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteSupportData)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.SupportData.DeleteSupportDataSummary, Description = DioceseSwaggerOperationDocs.SupportData.DeleteSupportDataDescription)]
        public async Task<IActionResult> DeleteSupportData([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteSupportDataAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
