namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the works of the Congregation portal (Religious Congregations RC7), a Provincial's only (403 for a Local Superior). Every action needs a Congregation
    /// token and an active Provincial, checked fresh by CongregationAccessFilter; the scope comes from the token.
    /// Service Responsibility:
    /// - IPortalWorkService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess(CongregationPortalRole.Provincial)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalWork.ControllerDescription)]
    public class PortalWorkController(IPortalWorkService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the works in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works page of the portal.
        /// Request Flow: Client API GET -> PortalWorkController.GetWorks() -> IPortalWorkService.GetWorkListAsync() -> Database.
        /// Validation Details: PortalWorkQueryDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalWorkService.GetWorkListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalWorkListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetWorks)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalWork.GetWorksSummary, Description = DioceseSwaggerOperationDocs.PortalWork.GetWorksDescription)]
        public async Task<IActionResult> GetWorks([FromQuery] PortalWorkQueryDTO query)
        {
            return ApiResultArgs(await service.GetWorkListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one work in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the work form.
        /// Request Flow: Client API GET -> PortalWorkController.GetWork() -> IPortalWorkService.GetWorkByIdAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalWorkService.GetWorkByIdAsync().
        /// Response Details: Standard ResultArgs holding a CongregationWorkDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The work.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such work in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalWork.GetWorkSummary, Description = DioceseSwaggerOperationDocs.PortalWork.GetWorkDescription)]
        public async Task<IActionResult> GetWork([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetWorkByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the work form.
        /// Request Flow: Client API GET -> PortalWorkController.GetWorkOptions() -> IPortalWorkService.GetWorkOptionsAsync() -> Database.
        /// Validation Details: PortalWorkOptionQueryDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalWorkService.GetWorkOptionsAsync().
        /// Response Details: Standard ResultArgs holding a PortalWorkOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetWorkOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalWork.GetWorkOptionsSummary, Description = DioceseSwaggerOperationDocs.PortalWork.GetWorkOptionsDescription)]
        public async Task<IActionResult> GetWorkOptions([FromQuery] PortalWorkOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetWorkOptionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Work form.
        /// Request Flow: Client API POST -> PortalWorkController.SaveWork() -> IPortalWorkService.AddWorkAsync() -> Database.
        /// Validation Details: CongregationWorkDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalWorkService.AddWorkAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">The presence is not in scope.</response>
        /// <response code="409">Another work of the presence has the name.</response>
        /// <response code="422">The parish, institution or type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalWork.SaveWorkSummary, Description = DioceseSwaggerOperationDocs.PortalWork.SaveWorkDescription)]
        public async Task<IActionResult> SaveWork([FromBody] CongregationWorkDTO input)
        {
            return ApiResultArgs(await service.AddWorkAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Work form.
        /// Request Flow: Client API PUT -> PortalWorkController.UpdateWork() -> IPortalWorkService.UpdateWorkAsync() -> Database.
        /// Validation Details: CongregationWorkUpdateDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalWorkService.UpdateWorkAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such work in scope.</response>
        /// <response code="409">Another work of the presence has the name.</response>
        /// <response code="422">The parish, institution or type is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalWork.UpdateWorkSummary, Description = DioceseSwaggerOperationDocs.PortalWork.UpdateWorkDescription)]
        public async Task<IActionResult> UpdateWork([FromBody] CongregationWorkUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateWorkAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Works page.
        /// Request Flow: Client API DELETE -> PortalWorkController.DeleteWork() -> IPortalWorkService.DeleteWorkAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalWorkService.DeleteWorkAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such work in scope.</response>
        /// <response code="409">The work has current assignments.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteWork)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalWork.DeleteWorkSummary, Description = DioceseSwaggerOperationDocs.PortalWork.DeleteWorkDescription)]
        public async Task<IActionResult> DeleteWork([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteWorkAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
