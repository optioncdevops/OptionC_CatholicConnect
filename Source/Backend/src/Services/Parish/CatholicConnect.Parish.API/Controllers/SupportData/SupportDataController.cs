namespace CatholicConnect.Parish.API.Controllers.SupportData
{
    /// <summary>
    /// API controller for the Data Acquisition screen of the Parish microservice (menu feature "Data Acquisition"): the Song Category, User Role, Study Level,
    /// Program, Occupation, Blogs and Forums Category and Tag lists of the signed-in user's parish. Every action needs a signed-in user with the right on the
    /// feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ISupportDataService applies the business rules and returns ResultArgs; the parish, the creator and the updater are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.DataAcquisition)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.SupportData.ControllerDescription)]
    public class SupportDataController(ISupportDataService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the selected node (server-side paging, search and sort); the Program node can be filtered by study level.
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
        [ActionName(ApiActionName.Parish.GetSupportData)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SupportData.GetSupportDataSummary, Description = ParishSwaggerOperationDocs.SupportData.GetSupportDataDescription)]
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
        /// <response code="404">No such row in the node of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSupportDataById)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SupportData.GetSupportDataByIdSummary, Description = ParishSwaggerOperationDocs.SupportData.GetSupportDataByIdDescription)]
        public async Task<IActionResult> GetSupportDataById([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.GetSupportDataByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the study levels of the parish for the Program modal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Study Level select of the Program modal and the study level filter of the Program list.
        /// Request Flow: Client API GET -> SupportDataController.GetStudyLevelOptions() -> ISupportDataService.GetStudyLevelOptionListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISupportDataService.GetStudyLevelOptionListAsync().
        /// Response Details: Standard ResultArgs holding a list of SupportDataBaseResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The study levels.</returns>
        /// <response code="200">The study levels.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetStudyLevelOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SupportData.GetStudyLevelOptionsSummary, Description = ParishSwaggerOperationDocs.SupportData.GetStudyLevelOptionsDescription)]
        public async Task<IActionResult> GetStudyLevelOptions()
        {
            return ApiResultArgs(await service.GetStudyLevelOptionListAsync(), APIHttpType.HttpGet);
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
        /// <param name="input">The node, the name and, for a program, the study level.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name already exists in the list of the parish.</response>
        /// <response code="422">The study level of the program is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSupportData)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SupportData.SaveSupportDataSummary, Description = ParishSwaggerOperationDocs.SupportData.SaveSupportDataDescription)]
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
        /// <param name="input">The node, the identifier, the new name and, for a program, the study level.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the row is a global role.</response>
        /// <response code="404">No such row in the node of the parish.</response>
        /// <response code="409">The name already exists in the list of the parish.</response>
        /// <response code="422">The study level is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateSupportData)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SupportData.UpdateSupportDataSummary, Description = ParishSwaggerOperationDocs.SupportData.UpdateSupportDataDescription)]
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
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The node or identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the row is a global role.</response>
        /// <response code="404">No such row in the node of the parish.</response>
        /// <response code="409">The row is in use.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteSupportData)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SupportData.DeleteSupportDataSummary, Description = ParishSwaggerOperationDocs.SupportData.DeleteSupportDataDescription)]
        public async Task<IActionResult> DeleteSupportData([FromQuery] SupportDataKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteSupportDataAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
