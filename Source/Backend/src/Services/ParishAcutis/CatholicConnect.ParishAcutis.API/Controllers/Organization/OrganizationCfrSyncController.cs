namespace CatholicConnect.ParishAcutis.API.Controllers.Organization
{
    /// <summary>
    /// API controller of the CFR sync of a Donor and Event organisation (the CFR Sync tab of Edit Organization; owner decision 2026-11-26: moved from Donor's SuperAdmin
    /// organisation page). The organisation is the one chosen on the screen and is sent in the request; the right is feature 14 (Organizations), checked on the server by
    /// FeatureAccessFilter (Read for the reads, Read/Write for the changes).
    /// Service Responsibility:
    /// - The EDCommon ICfrSyncService of the Event and Donor services applies the business rules on the Donor and Event database and returns ResultArgs; the signed-in
    ///   user is the one of UserContextData (an Acutis user, stored as the audit value of the Enable CFR switch).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Organizations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.ControllerDescription)]
    public class OrganizationCfrSyncController(EdICfrSyncService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the CFR sync status of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the CFR Sync tab.
        /// Request Flow: Client API GET -> OrganizationCfrSyncController.GetCfrSyncStatus() -> ICfrSyncService.GetCfrSyncStatusAsync() (EDCommon) -> Database (optionccom_ed).
        /// Validation Details: OrganizationCfrOrganizationDTOValidator runs before the action; FeatureAccessFilter needs Read on feature 14.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncStatusAsync().
        /// Response Details: Standard ResultArgs holding a CfrSyncOverviewResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>The overview.</returns>
        /// <response code="200">The overview.</response>
        /// <response code="400">The organisation is missing or not positive.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">The role has no right on Organizations.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncStatus)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.GetCfrSyncStatusSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.GetCfrSyncStatusDescription)]
        public async Task<IActionResult> GetCfrSyncStatus([FromQuery] EdCfrOrganizationDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncStatusAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the organisation and its eligible users with the CFR status of each.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync tab (who is migrated).
        /// Request Flow: Client API GET -> OrganizationCfrSyncController.GetCfrSyncList() -> ICfrSyncService.GetCfrSyncListAsync() (EDCommon) -> Database (optionccom_ed).
        /// Validation Details: OrganizationCfrSyncListQueryDTOValidator runs before the action; FeatureAccessFilter needs Read on feature 14.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.GetCfrSyncListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CfrSyncListRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The organisation, the status tab (optional), paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The organisation or the paging is invalid.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">The role has no right on Organizations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCfrSyncList)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.GetCfrSyncListSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.GetCfrSyncListDescription)]
        public async Task<IActionResult> GetCfrSyncList([FromQuery] EdCfrSyncListQueryDTO query)
        {
            return ApiResultArgs(await service.GetCfrSyncListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends the organisation and its users to CFR: the chosen users, or the next batch of users that are not synced yet.
        /// </summary>
        /// <remarks>
        /// Purpose: Sync Users and the Retry of one row on the CFR Sync tab.
        /// Request Flow: Client API POST -> OrganizationCfrSyncController.RunCfrSync() -> ICfrSyncService.RunCfrSyncAsync() (EDCommon) -> CFR.Sync and Database (optionccom_ed).
        /// Validation Details: OrganizationCfrSyncRunDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on feature 14.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.RunCfrSyncAsync().
        /// Response Details: Standard ResultArgs holding the run result with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation and, for a retry, the chosen users.</param>
        /// <returns>The run result.</returns>
        /// <response code="200">The run result.</response>
        /// <response code="400">The organisation or the user list is invalid.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">The role cannot change Organizations.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="422">CFR is not enabled, not configured, or CFR refused the push.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.RunCfrSync)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.RunCfrSyncSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.RunCfrSyncDescription)]
        public async Task<IActionResult> RunCfrSync([FromBody] EdCfrSyncRunDTO input)
        {
            return ApiResultArgs(await service.RunCfrSyncAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Turns Enable CFR on or off for an organisation; turning it on pushes the organisation and its primary administrator to CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable CFR switch of the CFR Sync tab.
        /// Request Flow: Client API PUT -> OrganizationCfrSyncController.UpdateCfrEnabled() -> ICfrSyncService.UpdateCfrEnabledAsync() (EDCommon) -> Database (optionccom_ed) and CFR.Sync.
        /// Validation Details: OrganizationCfrEnableDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on feature 14.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrSyncService.UpdateCfrEnabledAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>The run result.</returns>
        /// <response code="200">The switch was saved (and, when turned on, the push result).</response>
        /// <response code="400">The organisation is missing or not positive.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">The role cannot change Organizations.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="422">CFR cannot be enabled (no Admin account, not configured) or CFR refused the push.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateCfrEnabled)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.UpdateCfrEnabledSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationCfrSync.UpdateCfrEnabledDescription)]
        public async Task<IActionResult> UpdateCfrEnabled([FromBody] EdCfrEnableDTO input)
        {
            return ApiResultArgs(await service.UpdateCfrEnabledAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
