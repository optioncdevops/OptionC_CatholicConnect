namespace CatholicConnect.Congregation.API.Controllers.Formation
{
    /// <summary>
    /// API controller of the formation of the Congregation portal (Religious Congregations RC7). Every action needs a Congregation token and an active congregation account,
    /// checked fresh by FeatureAccessFilter; the scope comes from the token (a Local Superior: the current residents of the house). The portal writes the formation
    /// rows itself.
    /// Service Responsibility:
    /// - IFormationService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Formation)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Formation.ControllerDescription)]
    public class FormationController(IFormationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in formation in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation page of the portal.
        /// Request Flow: Client API GET -> FormationController.GetFormation() -> IFormationService.GetFormationListAsync() -> Database.
        /// Validation Details: FormationQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetFormationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FormationListResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence and stage values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetFormation)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Formation.GetFormationSummary, Description = CongregationSwaggerOperationDocs.Formation.GetFormationDescription)]
        public async Task<IActionResult> GetFormation([FromQuery] FormationQueryDTO query)
        {
            return ApiResultArgs(await service.GetFormationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the formation rows of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation tab of the Member Details page.
        /// Request Flow: Client API GET -> FormationController.GetMemberFormation() -> IFormationService.GetMemberFormationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetMemberFormationAsync().
        /// Response Details: Standard ResultArgs holding a CongregationMemberFormationResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The member and its rows.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetMemberFormation)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Formation.GetMemberFormationSummary, Description = CongregationSwaggerOperationDocs.Formation.GetMemberFormationDescription)]
        public async Task<IActionResult> GetMemberFormation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberFormationAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the formation stages of the congregation's type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage select and filter.
        /// Request Flow: Client API GET -> FormationController.GetFormationStageOptions() -> IFormationService.GetStageOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetStageOptionsAsync().
        /// Response Details: Standard ResultArgs holding the stages with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">The stages.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetFormationStageOptions)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Formation.GetFormationStageOptionsSummary, Description = CongregationSwaggerOperationDocs.Formation.GetFormationStageOptionsDescription)]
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
        /// Request Flow: Client API POST -> FormationController.SaveMemberFormation() -> IFormationService.SaveMemberFormationAsync() -> Database.
        /// Validation Details: FormationRowDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.SaveMemberFormationAsync().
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
        [ActionName(ApiActionName.Congregation.SaveMemberFormation)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Formation.SaveMemberFormationSummary, Description = CongregationSwaggerOperationDocs.Formation.SaveMemberFormationDescription)]
        public async Task<IActionResult> SaveMemberFormation([FromBody] FormationRowDTO input)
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
        /// Request Flow: Client API DELETE -> FormationController.DeleteMemberFormation() -> IFormationService.DeleteMemberFormationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.DeleteMemberFormationAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The formation row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such row in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Congregation.DeleteMemberFormation)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Formation.DeleteMemberFormationSummary, Description = CongregationSwaggerOperationDocs.Formation.DeleteMemberFormationDescription)]
        public async Task<IActionResult> DeleteMemberFormation([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberFormationAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
