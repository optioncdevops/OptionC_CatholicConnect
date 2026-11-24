namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the Approvals controllers of the Religious Men and Religious Women Congregations menus (phase RC8, decisions RC11, RC19 and RC20). Each
    /// derived controller fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationApprovalService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation approval service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationApprovalControllerBase(ICongregationApprovalService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the proposed assignments and parish links of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approvals list of a congregation menu and the Approvals tab of Congregation Details.
        /// Request Flow: Client API GET -> {Men|Women}CongregationApprovalController.GetApprovals() -> ICongregationApprovalService.GetListAsync() -> Database.
        /// Validation Details: CongregationApprovalQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationApprovalService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationApprovalListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetApprovals)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationApproval.GetApprovalsSummary, Description = DioceseSwaggerOperationDocs.CongregationApproval.GetApprovalsDescription)]
        public async Task<IActionResult> GetApprovals([FromQuery] CongregationApprovalQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one proposed assignment or parish link of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Decline dialogs.
        /// Request Flow: Client API GET -> {Men|Women}CongregationApprovalController.GetApproval() -> ICongregationApprovalService.GetAsync() -> Database.
        /// Validation Details: CongregationApprovalItemDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationApprovalService.GetAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationApprovalResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="item">The item kind and row.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="400">The item kind or row is invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such item of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetApproval)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationApproval.GetApprovalSummary, Description = DioceseSwaggerOperationDocs.CongregationApproval.GetApprovalDescription)]
        public async Task<IActionResult> GetApproval([FromQuery] CongregationApprovalItemDTO item)
        {
            return ApiResultArgs(await service.GetAsync(type, item), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the number of pending items of every congregation of the type in the signed-in user's diocese that has any.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending column of the congregation list.
        /// Request Flow: Client API GET -> {Men|Women}CongregationApprovalController.GetPendingCounts() -> ICongregationApprovalService.GetPendingCountsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationApprovalService.GetPendingCountsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationPendingCountResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPendingCounts)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationApproval.GetPendingCountsSummary, Description = DioceseSwaggerOperationDocs.CongregationApproval.GetPendingCountsDescription)]
        public async Task<IActionResult> GetPendingCounts()
        {
            return ApiResultArgs(await service.GetPendingCountsAsync(type), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns whether the congregation manages the records of a presence in its portal (the read-only switch, RC20).
        /// </summary>
        /// <remarks>
        /// Purpose: Congregation Details hides the write buttons of the Houses, Members, Assignments, Away And Abroad and Works tabs when the switch is on.
        /// Request Flow: Client API GET -> {Men|Women}CongregationApprovalController.GetPortalManaged() -> ICongregationApprovalService.GetPortalManagedAsync() -> Database.
        /// Validation Details: CongregationPortalManagedQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer (the writes are refused by the services themselves).
        /// Service Interaction: Calls ICongregationApprovalService.GetPortalManagedAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationPortalManagedResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The presence.</param>
        /// <returns>The switch.</returns>
        /// <response code="200">The switch.</response>
        /// <response code="400">The presence is missing.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPortalManaged)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationApproval.GetPortalManagedSummary, Description = DioceseSwaggerOperationDocs.CongregationApproval.GetPortalManagedDescription)]
        public async Task<IActionResult> GetPortalManaged([FromQuery] CongregationPortalManagedQueryDTO query)
        {
            return ApiResultArgs(await service.GetPortalManagedAsync(type, query?.PresenceId ?? 0), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending item of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve button of the Approvals list and tab.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationApprovalController.ApproveItem() -> ICongregationApprovalService.ApproveAsync() -> Database.
        /// Validation Details: CongregationApprovalDecisionDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationApprovalService.ApproveAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200 "Approved Successfully.", or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The item and the optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such item of the type in the diocese.</response>
        /// <response code="409">The item is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.ApproveItem)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationApproval.ApproveItemSummary, Description = DioceseSwaggerOperationDocs.CongregationApproval.ApproveItemDescription)]
        public async Task<IActionResult> ApproveItem([FromBody] CongregationApprovalDecisionDTO input)
        {
            return ApiResultArgs(await service.ApproveAsync(type, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Declines a pending item of the type in the signed-in user's diocese with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: The Decline button of the Approvals list and tab.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationApprovalController.DeclineItem() -> ICongregationApprovalService.DeclineAsync() -> Database.
        /// Validation Details: CongregationApprovalDeclineDTOValidator runs before the action (the note is required); FeatureAccessFilter checks the Read/Write right on
        /// the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationApprovalService.DeclineAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200 "Declined Successfully.", or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The item and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Declined.</response>
        /// <response code="400">The note is missing or a value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such item of the type in the diocese.</response>
        /// <response code="409">The item is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.DeclineItem)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationApproval.DeclineItemSummary, Description = DioceseSwaggerOperationDocs.CongregationApproval.DeclineItemDescription)]
        public async Task<IActionResult> DeclineItem([FromBody] CongregationApprovalDeclineDTO input)
        {
            return ApiResultArgs(await service.DeclineAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }

    /// <summary>
    /// API controller for the Approvals inbox of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationApprovalControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation approval service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationApproval.MenCongregationApprovalControllerDescription)]
    public sealed class MenCongregationApprovalController(ICongregationApprovalService service): CongregationApprovalControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the Approvals inbox of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationApprovalControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation approval service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationApproval.WomenCongregationApprovalControllerDescription)]
    public sealed class WomenCongregationApprovalController(ICongregationApprovalService service): CongregationApprovalControllerBase(service, CongregationType.Women)
    {
    }
}
