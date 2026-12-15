namespace CatholicConnect.Parish.API.Controllers.SacramentalRecord
{
    /// <summary>
    /// API controller for the Sacramental Records page of the Member Portal (menu "My Family", feature 302, phase 16 step B): the register entries of the member
    /// linked to the signed-in account, or of the whole family when that member is its head (owner decision F4), from every parish, read only. Every action needs
    /// the right on the feature (role 10 Member Read Only by default).
    /// Service Responsibility:
    /// - ISacramentalRecordService returns ResultArgs; the parish and the account are the token's, and the member filter only narrows what the account may see.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.SacramentalRecords)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.SacramentalRecord.ControllerDescription)]
    public class SacramentalRecordController(ISacramentalRecordService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the members whose records the signed-in member may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Member filter of the Sacramental Records page.
        /// Request Flow: Client API GET -> SacramentalRecordController.GetMySacramentalRecordMembers() -> ISacramentalRecordService.GetViewableMembersAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentalRecordService.GetViewableMembersAsync().
        /// Response Details: Standard ResultArgs holding a list of SacramentalRecordMemberResult with status 200, or 401, 403, 404 (the account is not linked to a member), 500.
        /// </remarks>
        /// <returns>The viewable members.</returns>
        /// <response code="200">The viewable members.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySacramentalRecordMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentalRecord.GetMySacramentalRecordMembersSummary, Description = ParishSwaggerOperationDocs.SacramentalRecord.GetMySacramentalRecordMembersDescription)]
        public async Task<IActionResult> GetMySacramentalRecordMembers()
        {
            return ApiResultArgs(await service.GetViewableMembersAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the register entries of the viewable members, optionally of one of them.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Sacramental Records page.
        /// Request Flow: Client API GET -> SacramentalRecordController.GetMySacramentalRecords() -> ISacramentalRecordService.GetRecordsAsync() -> Database.
        /// Validation Details: SacramentalRecordQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentalRecordService.GetRecordsAsync().
        /// Response Details: Standard ResultArgs holding a list of SacramentalRecordResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The member filter.</param>
        /// <returns>The entries.</returns>
        /// <response code="200">The entries.</response>
        /// <response code="400">The filter is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySacramentalRecords)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentalRecord.GetMySacramentalRecordsSummary, Description = ParishSwaggerOperationDocs.SacramentalRecord.GetMySacramentalRecordsDescription)]
        public async Task<IActionResult> GetMySacramentalRecords([FromQuery] SacramentalRecordQueryDTO query)
        {
            return ApiResultArgs(await service.GetRecordsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns whether each viewable member has received Baptism, First Communion, Confirmation and Marriage.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sacrament Status card of the Sacramental Records page and the Family Sacramental Status grid of the Family Profile.
        /// Request Flow: Client API GET -> SacramentalRecordController.GetMySacramentStatus() -> ISacramentalRecordService.GetSacramentStatusAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentalRecordService.GetSacramentStatusAsync().
        /// Response Details: Standard ResultArgs holding a list of SacramentStatusResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The status per viewable member.</returns>
        /// <response code="200">The status per viewable member.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The account is not linked to a member of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySacramentStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentalRecord.GetMySacramentStatusSummary, Description = ParishSwaggerOperationDocs.SacramentalRecord.GetMySacramentStatusDescription)]
        public async Task<IActionResult> GetMySacramentStatus()
        {
            return ApiResultArgs(await service.GetSacramentStatusAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
