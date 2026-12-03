namespace CatholicConnect.Seminary.API.Controllers.Formation
{
    /// <summary>
    /// API controller of Formation (feature 4; URD 5, 7.5, 8.5, 8.8): the grid of the seminarians in formation, the pending stage proposals, the lists of the page, the checks of a move, and the
    /// formation decisions. Every action needs a Seminary Portal token with an entered seminary and the right on the feature; approve, reject, assign Formator, out-of-order stage change and
    /// the leave decision also need the Formation Decisions group. Who may propose (his Formator or an Admin) and the Admin-only actions are checked in the database.
    /// Service Responsibility:
    /// - IFormationService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Formation)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Formation.ControllerDescription)]
    public class FormationController(IFormationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the formation grid.
        /// </summary>
        /// <remarks>
        /// Purpose: The Formation grid (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> FormationController.GetFormation() -> IFormationService.GetGridAsync() -> Database.
        /// Validation Details: FormationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Formation.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetGridAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FormationRowResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetFormation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.GetFormationSummary, Description = SeminarySwaggerOperationDocs.Formation.GetFormationDescription)]
        public async Task<IActionResult> GetFormation([FromQuery] FormationQueryDTO query)
        {
            return ApiResultArgs(await service.GetGridAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pending stage proposals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending Proposals card.
        /// Request Flow: Client API GET -> FormationController.GetFormationProposals() -> IFormationService.GetProposalsAsync() -> Database.
        /// Validation Details: ProposalQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Formation.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetProposalsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ProposalResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetFormationProposals)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.GetFormationProposalsSummary, Description = SeminarySwaggerOperationDocs.Formation.GetFormationProposalsDescription)]
        public async Task<IActionResult> GetFormationProposals([FromQuery] ProposalQueryDTO query)
        {
            return ApiResultArgs(await service.GetProposalsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Formation page and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the forms of the Formation page.
        /// Request Flow: Client API GET -> FormationController.GetFormationLookups() -> IFormationService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Formation.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding a FormationLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetFormationLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.GetFormationLookupsSummary, Description = SeminarySwaggerOperationDocs.Formation.GetFormationLookupsDescription)]
        public async Task<IActionResult> GetFormationLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the checks of a move of a seminarian to a stage.
        /// </summary>
        /// <remarks>
        /// Purpose: The checks shown in Propose Next Stage.
        /// Request Flow: Client API GET -> FormationController.GetProposalChecks() -> IFormationService.GetChecksAsync() -> Database.
        /// Validation Details: ProposalChecksQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Formation.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.GetChecksAsync().
        /// Response Details: Standard ResultArgs holding the list of ProposalCheckResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The seminarian and the stage.</param>
        /// <returns>The checks.</returns>
        /// <response code="200">The checks.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not a seminarian the caller sees.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetProposalChecks)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.GetProposalChecksSummary, Description = SeminarySwaggerOperationDocs.Formation.GetProposalChecksDescription)]
        public async Task<IActionResult> GetProposalChecks([FromQuery] ProposalChecksQueryDTO query)
        {
            return ApiResultArgs(await service.GetChecksAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Proposes the next stage of a seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: Propose Next Stage.
        /// Request Flow: Client API POST -> FormationController.ProposeStage() -> IFormationService.ProposeAsync() -> Database.
        /// Validation Details: ProposeStageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation; his Formator or an Admin is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.ProposeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The proposal was sent for approval.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, or not his Formator or an Admin.</response>
        /// <response code="404">Not a seminarian the caller sees.</response>
        /// <response code="422">The move, a check, the year level or the date is not possible.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Seminary.ProposeStage)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.ProposeStageSummary, Description = SeminarySwaggerOperationDocs.Formation.ProposeStageDescription)]
        public async Task<IActionResult> ProposeStage([FromBody] ProposeStageDTO input)
        {
            return ApiResultArgs(await service.ProposeAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending stage proposal.
        /// </summary>
        /// <remarks>
        /// Purpose: Approve.
        /// Request Flow: Client API PUT -> FormationController.ApproveProposal() -> IFormationService.ApproveAsync() -> Database.
        /// Validation Details: ProposalDecisionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.ApproveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The proposal.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The seminarian moved to the proposed stage.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a pending proposal of the seminary.</response>
        /// <response code="422">He is no longer Active, or the date is before the current stage.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Formation, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.ApproveProposal)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.ApproveProposalSummary, Description = SeminarySwaggerOperationDocs.Formation.ApproveProposalDescription)]
        public async Task<IActionResult> ApproveProposal([FromBody] ProposalDecisionDTO input)
        {
            return ApiResultArgs(await service.ApproveAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a pending stage proposal with a reason.
        /// </summary>
        /// <remarks>
        /// Purpose: Reject.
        /// Request Flow: Client API PUT -> FormationController.RejectProposal() -> IFormationService.RejectAsync() -> Database.
        /// Validation Details: RejectProposalDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.RejectAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The proposal and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The proposal was rejected.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a pending proposal of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Formation, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.RejectProposal)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.RejectProposalSummary, Description = SeminarySwaggerOperationDocs.Formation.RejectProposalDescription)]
        public async Task<IActionResult> RejectProposal([FromBody] RejectProposalDTO input)
        {
            return ApiResultArgs(await service.RejectAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Assigns a Formator to seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: Assign Formator.
        /// Request Flow: Client API PUT -> FormationController.AssignFormator() -> IFormationService.AssignFormatorAsync() -> Database.
        /// Validation Details: AssignFormatorDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.AssignFormatorAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The seminarians, the Formator and the first day.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The Formator was assigned.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">None of the seminarians is in formation.</response>
        /// <response code="422">Not an active Formator, a date before a current assignment, or he is the spiritual director of one of them.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Formation, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.AssignFormator)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.AssignFormatorSummary, Description = SeminarySwaggerOperationDocs.Formation.AssignFormatorDescription)]
        public async Task<IActionResult> AssignFormator([FromBody] AssignFormatorDTO input)
        {
            return ApiResultArgs(await service.AssignFormatorAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the spiritual director of a seminarian (name and dates only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record Spiritual Director.
        /// Request Flow: Client API PUT -> FormationController.SaveSpiritualDirector() -> IFormationService.SaveSpiritualDirectorAsync() -> Database.
        /// Validation Details: SpiritualDirectorDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation; the Admin role is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.SaveSpiritualDirectorAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The seminarian, the director and the dates.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The director was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, or not an Admin.</response>
        /// <response code="404">Not a seminarian in formation, or not a staff member.</response>
        /// <response code="422">A date before the open record, or the staff member is his Formator.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.SaveSpiritualDirector)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.SaveSpiritualDirectorSummary, Description = SeminarySwaggerOperationDocs.Formation.SaveSpiritualDirectorDescription)]
        public async Task<IActionResult> SaveSpiritualDirector([FromBody] SpiritualDirectorDTO input)
        {
            return ApiResultArgs(await service.SaveSpiritualDirectorAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves year level changes, all or nothing.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Year Levels.
        /// Request Flow: Client API PUT -> FormationController.SaveYearLevels() -> IFormationService.SaveYearLevelsAsync() -> Database.
        /// Validation Details: YearLevelChangesDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation; the Admin role is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.SaveYearLevelsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The changes.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The year levels were saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, or not an Admin.</response>
        /// <response code="404">None of the seminarians is in formation.</response>
        /// <response code="422">A year level is not of his current stage.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.SaveYearLevels)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.SaveYearLevelsSummary, Description = SeminarySwaggerOperationDocs.Formation.SaveYearLevelsDescription)]
        public async Task<IActionResult> SaveYearLevels([FromBody] YearLevelChangesDTO input)
        {
            return ApiResultArgs(await service.SaveYearLevelsAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records an out-of-order stage change with the sponsor's approval.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Stage Out Of Order.
        /// Request Flow: Client API PUT -> FormationController.SkipStage() -> IFormationService.SkipStageAsync() -> Database.
        /// Validation Details: SkipStageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.SkipStageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The move, the reason and the sponsor's approval.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The stage was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a seminarian in formation.</response>
        /// <response code="422">Not Active, the same stage, the year level or the date is not possible.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Formation, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.SkipStage)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.SkipStageSummary, Description = SeminarySwaggerOperationDocs.Formation.SkipStageDescription)]
        public async Task<IActionResult> SkipStage([FromBody] SkipStageDTO input)
        {
            return ApiResultArgs(await service.SkipStageAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the sponsor's decision on the leave that waits for it.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Sponsor Decision on a leave.
        /// Request Flow: Client API PUT -> FormationController.DecideLeave() -> IFormationService.DecideLeaveAsync() -> Database.
        /// Validation Details: LeaveDecisionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Formation and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFormationService.DecideLeaveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The seminarian and the decision.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The decision was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">No leave of the seminarian waits for the sponsor.</response>
        /// <response code="422">The decision is dated before the leave was recorded.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Formation, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.DecideLeave)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Formation.DecideLeaveSummary, Description = SeminarySwaggerOperationDocs.Formation.DecideLeaveDescription)]
        public async Task<IActionResult> DecideLeave([FromBody] LeaveDecisionDTO input)
        {
            return ApiResultArgs(await service.DecideLeaveAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
