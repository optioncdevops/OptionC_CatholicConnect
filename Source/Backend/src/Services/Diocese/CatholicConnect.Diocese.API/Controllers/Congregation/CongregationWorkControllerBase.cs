namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the work controllers (phase RC5) of the Religious Men and Religious Women Congregations menus (decision RC11: one base controller, two menus). Each
    /// derived controller fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationWorkService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation work service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationWorkControllerBase(ICongregationWorkService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the works of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works tab of the Congregation Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationWorkController.GetWorks() -> ICongregationWorkService.GetListAsync() -> Database.
        /// Validation Details: CongregationWorkQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationWorkService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationWorkListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort, active and work type filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetWorks)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationWork.GetWorksSummary, Description = DioceseSwaggerOperationDocs.CongregationWork.GetWorksDescription)]
        public async Task<IActionResult> GetWorks([FromQuery] CongregationWorkQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one work of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Work dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationWorkController.GetWork() -> ICongregationWorkService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationWorkService.GetByIdAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationWorkDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>The work.</returns>
        /// <response code="200">The work.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such work of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationWork.GetWorkSummary, Description = DioceseSwaggerOperationDocs.CongregationWork.GetWorkDescription)]
        public async Task<IActionResult> GetWork([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active work types and the active works of every congregation in the signed-in user's diocese matching the search.
        /// </summary>
        /// <remarks>
        /// Purpose: The Work Type select of the work form and the Type filter of the Works tab; the works of the diocese for a work select (RC7).
        /// Request Flow: Client API GET -> {Men|Women}CongregationWorkController.GetWorkOptions() -> ICongregationWorkService.GetOptionsAsync() -> Database.
        /// Validation Details: CongregationWorkOptionsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationWorkService.GetOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationWorkOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The prefix of the work name.</param>
        /// <returns>The work types and the works.</returns>
        /// <response code="200">The two lists.</response>
        /// <response code="400">The search is too long.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetWorkOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationWork.GetWorkOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationWork.GetWorkOptionsDescription)]
        public async Task<IActionResult> GetWorkOptions([FromQuery] CongregationWorkOptionsQueryDTO query)
        {
            return ApiResultArgs(await service.GetOptionsAsync(type, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Work dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationWorkController.SaveWork() -> ICongregationWorkService.AddAsync() -> Database.
        /// Validation Details: CongregationWorkDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationWorkService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="409">A work of the congregation has the name.</response>
        /// <response code="422">The parish or the parish institution is not in the diocese, or the work type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationWork.SaveWorkSummary, Description = DioceseSwaggerOperationDocs.CongregationWork.SaveWorkDescription)]
        public async Task<IActionResult> SaveWork([FromBody] CongregationWorkDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Work dialog.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationWorkController.UpdateWork() -> ICongregationWorkService.UpdateAsync() -> Database.
        /// Validation Details: CongregationWorkUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationWorkService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The work and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such work of the type in the diocese.</response>
        /// <response code="409">Another work of the congregation has the name.</response>
        /// <response code="422">The parish or the parish institution is not in the diocese, or the work type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationWork.UpdateWorkSummary, Description = DioceseSwaggerOperationDocs.CongregationWork.UpdateWorkDescription)]
        public async Task<IActionResult> UpdateWork([FromBody] CongregationWorkUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Works tab.
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationWorkController.DeleteWork() -> ICongregationWorkService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationWorkService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such work of the type in the diocese.</response>
        /// <response code="409">The work has current assignments.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationWork.DeleteWorkSummary, Description = DioceseSwaggerOperationDocs.CongregationWork.DeleteWorkDescription)]
        public async Task<IActionResult> DeleteWork([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
