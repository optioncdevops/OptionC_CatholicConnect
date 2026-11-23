namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the formation of the Congregation portal (Religious Congregations RC7). Every action needs a Congregation token and an active congregation account,
    /// checked fresh by CongregationAccessFilter; the scope comes from the token (a Local Superior: the current residents of the house). The portal writes the formation
    /// rows itself.
    /// Service Responsibility:
    /// - IPortalFormationService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalFormation.ControllerDescription)]
    public class PortalFormationController(IPortalFormationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in formation in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation page of the portal.
        /// Request Flow: Client API GET -> PortalFormationController.GetFormation() -> IPortalFormationService.GetFormationListAsync() -> Database.
        /// Validation Details: PortalFormationQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalFormationService.GetFormationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalFormationListResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence and stage values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetFormation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalFormation.GetFormationSummary, Description = DioceseSwaggerOperationDocs.PortalFormation.GetFormationDescription)]
        public async Task<IActionResult> GetFormation([FromQuery] PortalFormationQueryDTO query)
        {
            return ApiResultArgs(await service.GetFormationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the formation rows of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation tab of the Member Details page.
        /// Request Flow: Client API GET -> PortalFormationController.GetMemberFormation() -> IPortalFormationService.GetMemberFormationAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalFormationService.GetMemberFormationAsync().
        /// Response Details: Standard ResultArgs holding a CongregationMemberFormationResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The member and its rows.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMemberFormation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalFormation.GetMemberFormationSummary, Description = DioceseSwaggerOperationDocs.PortalFormation.GetMemberFormationDescription)]
        public async Task<IActionResult> GetMemberFormation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberFormationAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the formation stages of the congregation's type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage select and filter.
        /// Request Flow: Client API GET -> PortalFormationController.GetFormationStageOptions() -> IPortalFormationService.GetStageOptionsAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalFormationService.GetStageOptionsAsync().
        /// Response Details: Standard ResultArgs holding the stages with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">The stages.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetFormationStageOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalFormation.GetFormationStageOptionsSummary, Description = DioceseSwaggerOperationDocs.PortalFormation.GetFormationStageOptionsDescription)]
        public async Task<IActionResult> GetFormationStageOptions()
        {
            return ApiResultArgs(await service.GetStageOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes a formation row of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The formation dialog of the Member Details page.
        /// Request Flow: Client API POST -> PortalFormationController.SaveMemberFormation() -> IPortalFormationService.SaveMemberFormationAsync() -> Database.
        /// Validation Details: PortalFormationRowDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalFormationService.SaveMemberFormationAsync().
        /// Response Details: Standard ResultArgs holding the row id with status 201 (new) or 200 (changed), or 400, 401, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The member, the row (null for a new one) and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such member or row in scope.</response>
        /// <response code="422">The member is a pastor, or the stage is not of the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveMemberFormation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalFormation.SaveMemberFormationSummary, Description = DioceseSwaggerOperationDocs.PortalFormation.SaveMemberFormationDescription)]
        public async Task<IActionResult> SaveMemberFormation([FromBody] PortalFormationRowDTO input)
        {
            return ApiResultArgs(await service.SaveMemberFormationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a formation row of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the formation rows.
        /// Request Flow: Client API DELETE -> PortalFormationController.DeleteMemberFormation() -> IPortalFormationService.DeleteMemberFormationAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalFormationService.DeleteMemberFormationAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such row in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteMemberFormation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalFormation.DeleteMemberFormationSummary, Description = DioceseSwaggerOperationDocs.PortalFormation.DeleteMemberFormationDescription)]
        public async Task<IActionResult> DeleteMemberFormation([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberFormationAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
