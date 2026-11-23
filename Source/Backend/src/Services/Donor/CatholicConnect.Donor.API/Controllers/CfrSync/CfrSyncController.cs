namespace CatholicConnect.Donor.API.Controllers.CfrSync
{
    /// <summary>
    /// API controller for the CFR sync of an organisation (the CFR Sync tab of the organisation page), for the SuperAdmin only, like the organisation screens. The
    /// organisation is the one chosen on the screen and is sent in the request; the role is re-checked on the server by DonorRoleAccessFilter.
    /// Service Responsibility:
    /// - ICfrSyncService applies the business rules and returns ResultArgs; the signed-in user is the one of UserContextData.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.SuperAdmin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.CfrSync.ControllerDescription)]
    public class CfrSyncController(ICfrSyncService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the CFR sync status of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the CFR Sync tab.
        /// Request Flow: Client API GET -> CfrSyncController.GetCfrSyncStatus() -> ICfrSyncService.GetCfrSyncStatusAsync() -> Database.
        /// Validation Details: CfrOrganizationDTOValidator runs before the action; DonorRoleAccessFilter allows the SuperAdmin only.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncStatusAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncOverviewResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>The overview.</returns>
        /// <response code="200">The overview.</response>
        /// <response code="400">The organisation is missing or not positive.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetCfrSyncStatus)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.CfrSync.GetCfrSyncStatusSummary, Description = DonorSwaggerOperationDocs.CfrSync.GetCfrSyncStatusDescription)]
        public async Task<IActionResult> GetCfrSyncStatus([FromQuery] CfrOrganizationDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncStatusAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the organisation and its eligible users with the CFR status of each.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync tab (who is migrated).
        /// Request Flow: Client API GET -> CfrSyncController.GetCfrSyncList() -> ICfrSyncService.GetCfrSyncListAsync() -> Database.
        /// Validation Details: CfrSyncListQueryDTOValidator runs before the action; DonorRoleAccessFilter allows the SuperAdmin only.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CfrSyncListRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The organisation, the status tab (optional), paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The organisation or the paging is invalid.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetCfrSyncList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.CfrSync.GetCfrSyncListSummary, Description = DonorSwaggerOperationDocs.CfrSync.GetCfrSyncListDescription)]
        public async Task<IActionResult> GetCfrSyncList([FromQuery] CfrSyncListQueryDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends the organisation and its users to CFR.Sync: Sync Users, and the Retry of one row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sync Users button and the Retry icon of a failed row on the CFR Sync tab.
        /// Request Flow: Client API POST -> CfrSyncController.RunCfrSync() -> ICfrSyncService.RunCfrSyncAsync() -> Database and CFR.Sync.
        /// Validation Details: CfrSyncRunDTOValidator runs before the action; DonorRoleAccessFilter allows the SuperAdmin only.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.RunCfrSyncAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncRunResult with status 200, or 400, 401, 403, 404, 412, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation and the optional users.</param>
        /// <returns>The run result.</returns>
        /// <response code="200">The sync ran.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="412">CFR.Sync is not configured.</response>
        /// <response code="422">Enable CFR is off, or a push was refused.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.RunCfrSync)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.CfrSync.RunCfrSyncSummary, Description = DonorSwaggerOperationDocs.CfrSync.RunCfrSyncDescription)]
        public async Task<IActionResult> RunCfrSync([FromBody] CfrSyncRunDTO input)
        {
            return ApiResultArgs(await service.RunCfrSyncAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Turns Enable CFR on or off for an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable CFR switch of the CFR Sync tab.
        /// Request Flow: Client API PUT -> CfrSyncController.UpdateCfrEnabled() -> ICfrSyncService.UpdateCfrEnabledAsync() -> Database and CFR.Sync.
        /// Validation Details: CfrEnableDTOValidator runs before the action; DonorRoleAccessFilter allows the SuperAdmin only.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.UpdateCfrEnabledAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncRunResult with status 200, or 400, 401, 403, 404, 412, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>The run result.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="412">CFR.Sync is not configured.</response>
        /// <response code="422">The organisation has no Admin account, or the push was refused after the save.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.UpdateCfrEnabled)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.CfrSync.UpdateCfrEnabledSummary, Description = DonorSwaggerOperationDocs.CfrSync.UpdateCfrEnabledDescription)]
        public async Task<IActionResult> UpdateCfrEnabled([FromBody] CfrEnableDTO input)
        {
            return ApiResultArgs(await service.UpdateCfrEnabledAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
