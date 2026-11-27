namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the Religious Men and Religious Women Congregations controllers of the Diocese microservice (decision RC11: one base controller, two
    /// menus). Each derived controller fixes the type and carries its own menu feature (71 or 72), so the right of that menu entry is checked on the server.
    /// Service Responsibility:
    /// - ICongregationPresenceService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation presence service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationControllerBase(ICongregationPresenceService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregations of the type present in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregations tab (server-side paging, search, sort and status filter).
        /// Request Flow: Client API GET -> {Men|Women}CongregationController.GetCongregations() -> ICongregationPresenceService.GetListAsync() -> Database.
        /// Validation Details: CongregationPresenceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationPresenceListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCongregations)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.GetCongregationsSummary, Description = DioceseSwaggerOperationDocs.Congregation.GetCongregationsDescription)]
        public async Task<IActionResult> GetCongregations([FromQuery] CongregationPresenceQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one congregation of the type present in the signed-in user's diocese with the master card and the tab counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregation Details page and the edit form.
        /// Request Flow: Client API GET -> {Men|Women}CongregationController.GetCongregation() -> ICongregationPresenceService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.GetByIdAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationPresenceDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence.</returns>
        /// <response code="200">The presence.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCongregation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.GetCongregationSummary, Description = DioceseSwaggerOperationDocs.Congregation.GetCongregationDescription)]
        public async Task<IActionResult> GetCongregation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active congregations of the type present in the signed-in user's diocese for a select.
        /// </summary>
        /// <remarks>
        /// Purpose: The congregation selects of the later tabs (works, assignments).
        /// Request Flow: Client API GET -> {Men|Women}CongregationController.GetCongregationOptions() -> ICongregationPresenceService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.GetOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationPresenceOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The presences.</returns>
        /// <response code="200">The presences.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCongregationOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.GetCongregationOptionsSummary, Description = DioceseSwaggerOperationDocs.Congregation.GetCongregationOptionsDescription)]
        public async Task<IActionResult> GetCongregationOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(type), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active congregations of the type not yet present in the diocese whose name or abbreviation starts with the search text.
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Congregation select of the Add Congregation dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationController.GetMasterOptions() -> ICongregationPresenceService.GetMasterOptionsAsync() -> Database.
        /// Validation Details: CongregationMasterQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.GetMasterOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationMasterOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search text.</param>
        /// <returns>At most 20 congregations.</returns>
        /// <response code="200">The congregations.</response>
        /// <response code="400">The search text is too long.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMasterOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.GetMasterOptionsSummary, Description = DioceseSwaggerOperationDocs.Congregation.GetMasterOptionsDescription)]
        public async Task<IActionResult> GetMasterOptions([FromQuery] CongregationMasterQueryDTO query)
        {
            return ApiResultArgs(await service.GetMasterOptionsAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active provinces of a congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Province select of the Add Congregation dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationController.GetProvinceOptions() -> ICongregationPresenceService.GetProvinceOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.GetProvinceOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationProvinceOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="congregationId">The congregation of the master.</param>
        /// <returns>The provinces.</returns>
        /// <response code="200">The provinces.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetProvinceOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.GetProvinceOptionsSummary, Description = DioceseSwaggerOperationDocs.Congregation.GetProvinceOptionsDescription)]
        public async Task<IActionResult> GetProvinceOptions([FromQuery] int congregationId)
        {
            return ApiResultArgs(await service.GetProvinceOptionsAsync(type, congregationId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation of the master of the type to the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Congregation dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationController.SaveCongregation() -> ICongregationPresenceService.AddAsync() -> Database.
        /// Validation Details: CongregationPresenceDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The congregation, province and arrival date.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="409">The congregation is already present in the diocese.</response>
        /// <response code="422">The congregation is not available or the province belongs to another congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveCongregation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.SaveCongregationSummary, Description = DioceseSwaggerOperationDocs.Congregation.SaveCongregationDescription)]
        public async Task<IActionResult> SaveCongregation([FromBody] CongregationPresenceDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the type present in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationController.UpdateCongregation() -> ICongregationPresenceService.UpdateAsync() -> Database.
        /// Validation Details: CongregationPresenceUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The presence fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="422">The province belongs to another congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCongregation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.UpdateCongregationSummary, Description = DioceseSwaggerOperationDocs.Congregation.UpdateCongregationDescription)]
        public async Task<IActionResult> UpdateCongregation([FromBody] CongregationPresenceUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a congregation of the type from the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Congregations tab.
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationController.DeleteCongregation() -> ICongregationPresenceService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationPresenceService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="409">The congregation has houses, parish links or documents.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCongregation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Congregation.DeleteCongregationSummary, Description = DioceseSwaggerOperationDocs.Congregation.DeleteCongregationDescription)]
        public async Task<IActionResult> DeleteCongregation([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
