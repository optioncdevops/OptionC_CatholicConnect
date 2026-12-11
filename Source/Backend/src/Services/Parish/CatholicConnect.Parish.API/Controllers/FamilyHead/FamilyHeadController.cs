namespace CatholicConnect.Parish.API.Controllers.FamilyHead
{
    /// <summary>
    /// API controller for the Head of Family of the Parish microservice (part of the menu feature "Families"): the Change Head Of Family dialog, the head
    /// history of the Family History page and the Head Of Family Report. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change the head. A Member (role 10) holds no right on the feature, so a member cannot change the own family's head.
    /// Service Responsibility:
    /// - IFamilyHeadService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Families)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyHead.ControllerDescription)]
    public class FamilyHeadController(IFamilyHeadService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the members of a family of the parish who may become its head.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the New Head Of Family select of the Change Head Of Family dialog.
        /// Request Flow: Client API GET -> FamilyHeadController.GetFamilyHeadCandidates() -> IFamilyHeadService.GetCandidatesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyHeadService.GetCandidatesAsync().
        /// Response Details: Standard ResultArgs holding a list of FamilyHeadCandidateResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The eligible members.</returns>
        /// <response code="200">The eligible members.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyHeadCandidates)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyHead.GetFamilyHeadCandidatesSummary, Description = ParishSwaggerOperationDocs.FamilyHead.GetFamilyHeadCandidatesDescription)]
        public async Task<IActionResult> GetFamilyHeadCandidates([FromQuery] int familyId)
        {
            return ApiResultArgs(await service.GetCandidatesAsync(familyId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the head changes of a family of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Head Of Family History section of the Family History page.
        /// Request Flow: Client API GET -> FamilyHeadController.GetFamilyHeadHistory() -> IFamilyHeadService.GetHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyHeadService.GetHistoryAsync().
        /// Response Details: Standard ResultArgs holding a list of FamilyHeadHistoryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The head changes.</returns>
        /// <response code="200">The head changes.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyHeadHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyHead.GetFamilyHeadHistorySummary, Description = ParishSwaggerOperationDocs.FamilyHead.GetFamilyHeadHistoryDescription)]
        public async Task<IActionResult> GetFamilyHeadHistory([FromQuery] int familyId)
        {
            return ApiResultArgs(await service.GetHistoryAsync(familyId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the families of the parish whose head is not valid.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Head Of Family Report.
        /// Request Flow: Client API GET -> FamilyHeadController.GetFamilyHeadIssues() -> IFamilyHeadService.GetIssuesAsync() -> Database.
        /// Validation Details: FamilyHeadIssueQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyHeadService.GetIssuesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyHeadIssueResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and issue filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyHeadIssues)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyHead.GetFamilyHeadIssuesSummary, Description = ParishSwaggerOperationDocs.FamilyHead.GetFamilyHeadIssuesDescription)]
        public async Task<IActionResult> GetFamilyHeadIssues([FromQuery] FamilyHeadIssueQueryDTO query)
        {
            return ApiResultArgs(await service.GetIssuesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Makes an eligible member the head of a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Head Of Family dialog.
        /// Request Flow: Client API POST -> FamilyHeadController.ChangeFamilyHead() -> IFamilyHeadService.ChangeHeadAsync() -> Database.
        /// Validation Details: FamilyHeadChangeDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyHeadService.ChangeHeadAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The family, the new head, the effective date and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such family in the parish.</response>
        /// <response code="422">The member is not eligible or is already the head.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ChangeFamilyHead)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyHead.ChangeFamilyHeadSummary, Description = ParishSwaggerOperationDocs.FamilyHead.ChangeFamilyHeadDescription)]
        public async Task<IActionResult> ChangeFamilyHead([FromBody] FamilyHeadChangeDTO input)
        {
            return ApiResultArgs(await service.ChangeHeadAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
