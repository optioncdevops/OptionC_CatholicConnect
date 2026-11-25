namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the formation controllers of the Religious Men and Religious Women Congregations menus (decision RC11: one base controller, two menus). Read only:
    /// the formation rows are changed on the person forms. Each derived controller fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationFormationService (DPCommon) applies the business rules and returns ResultArgs; the diocese is the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation formation service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationFormationControllerBase(ICongregationFormationService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in formation of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation tab of the Congregation Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationFormationController.GetFormation() -> ICongregationFormationService.GetListAsync() -> Database.
        /// Validation Details: CongregationFormationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationFormationService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationFormationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort and stage filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetFormation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationFormation.GetFormationSummary, Description = DioceseSwaggerOperationDocs.CongregationFormation.GetFormationDescription)]
        public async Task<IActionResult> GetFormation([FromQuery] CongregationFormationQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the formation history of one member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation tab of the Member Details page (read only; Edit opens the person form).
        /// Request Flow: Client API GET -> {Men|Women}CongregationFormationController.GetMemberFormation() -> ICongregationFormationService.GetMemberHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationFormationService.GetMemberHistoryAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationMemberFormationResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member and the formation rows.</returns>
        /// <response code="200">The member and the formation rows.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such member of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMemberFormation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationFormation.GetMemberFormationSummary, Description = DioceseSwaggerOperationDocs.CongregationFormation.GetMemberFormationDescription)]
        public async Task<IActionResult> GetMemberFormation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberHistoryAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active formation stages of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The stage filter of the Formation tab.
        /// Request Flow: Client API GET -> {Men|Women}CongregationFormationController.GetFormationStageOptions() -> ICongregationFormationService.GetStageOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationFormationService.GetStageOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationLookupOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The stages.</returns>
        /// <response code="200">The stages.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetFormationStageOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationFormation.GetFormationStageOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationFormation.GetFormationStageOptionsDescription)]
        public async Task<IActionResult> GetFormationStageOptions()
        {
            return ApiResultArgs(await service.GetStageOptionsAsync(type), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
