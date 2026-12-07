namespace CatholicConnect.Seminary.API.Controllers.Internship
{
    /// <summary>
    /// API controller of Internships (feature 7; URD 7.8, 8.6): sites, placements and their steps. Every action needs a Seminary Portal token with an entered seminary and the right on the
    /// feature; every change also needs the Administration group. Who sees which placement is checked in the database.
    /// Service Responsibility:
    /// - IInternshipService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Internships)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Internship.ControllerDescription)]
    public class InternshipController(IInternshipService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Internships pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement and site forms and the rating lists.
        /// Request Flow: Client API GET -> InternshipController.GetInternshipLookups() -> IInternshipService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Internships.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding an InternshipLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetInternshipLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.GetInternshipLookupsSummary, Description = SeminarySwaggerOperationDocs.Internship.GetInternshipLookupsDescription)]
        public async Task<IActionResult> GetInternshipLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the internship sites.
        /// </summary>
        /// <remarks>
        /// Purpose: The sites list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> InternshipController.GetSites() -> IInternshipService.GetSitesAsync() -> Database.
        /// Validation Details: SiteQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Internships.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.GetSitesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SiteResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSites)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.GetSitesSummary, Description = SeminarySwaggerOperationDocs.Internship.GetSitesDescription)]
        public async Task<IActionResult> GetSites([FromQuery] SiteQueryDTO query)
        {
            return ApiResultArgs(await service.GetSitesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the placements.
        /// </summary>
        /// <remarks>
        /// Purpose: The placements list (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> InternshipController.GetPlacements() -> IInternshipService.GetPlacementsAsync() -> Database.
        /// Validation Details: PlacementQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Internships.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.GetPlacementsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PlacementListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetPlacements)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.GetPlacementsSummary, Description = SeminarySwaggerOperationDocs.Internship.GetPlacementsDescription)]
        public async Task<IActionResult> GetPlacements([FromQuery] PlacementQueryDTO query)
        {
            return ApiResultArgs(await service.GetPlacementsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one placement.
        /// </summary>
        /// <remarks>
        /// Purpose: The placement page.
        /// Request Flow: Client API GET -> InternshipController.GetPlacement() -> IInternshipService.GetPlacementAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Internships; who sees which placement is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.GetPlacementAsync().
        /// Response Details: Standard ResultArgs holding a PlacementDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The placement.</param>
        /// <returns>The placement.</returns>
        /// <response code="200">The placement.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not a placement the caller sees.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetPlacement)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.GetPlacementSummary, Description = SeminarySwaggerOperationDocs.Internship.GetPlacementDescription)]
        public async Task<IActionResult> GetPlacement(int id)
        {
            return ApiResultArgs(await service.GetPlacementAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an internship site.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Site.
        /// Request Flow: Client API POST -> InternshipController.AddSite() -> IInternshipService.AddSiteAsync() -> Database.
        /// Validation Details: SiteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.AddSiteAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The site was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">The type, state, country or parish does not exist.</response>
        /// <response code="409">A site of that name exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.AddSite)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.AddSiteSummary, Description = SeminarySwaggerOperationDocs.Internship.AddSiteDescription)]
        public async Task<IActionResult> AddSite([FromBody] SiteDTO input)
        {
            return ApiResultArgs(await service.AddSiteAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Proposes a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Placement.
        /// Request Flow: Client API POST -> InternshipController.AddPlacement() -> IInternshipService.AddPlacementAsync() -> Database.
        /// Validation Details: PlacementDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.AddPlacementAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The placement was proposed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">The seminarian, site or type is not of the seminary.</response>
        /// <response code="422">No supervisor on the form or on the site.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.AddPlacement)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.AddPlacementSummary, Description = SeminarySwaggerOperationDocs.Internship.AddPlacementDescription)]
        public async Task<IActionResult> AddPlacement([FromBody] PlacementDTO input)
        {
            return ApiResultArgs(await service.AddPlacementAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes an internship site.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Site.
        /// Request Flow: Client API PUT -> InternshipController.UpdateSite() -> IInternshipService.UpdateSiteAsync() -> Database.
        /// Validation Details: UpdateSiteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.UpdateSiteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The site.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The site was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a site of the seminary.</response>
        /// <response code="409">A site of that name exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.UpdateSite)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.UpdateSiteSummary, Description = SeminarySwaggerOperationDocs.Internship.UpdateSiteDescription)]
        public async Task<IActionResult> UpdateSite([FromBody] UpdateSiteDTO input)
        {
            return ApiResultArgs(await service.UpdateSiteAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes a proposed placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Placement.
        /// Request Flow: Client API PUT -> InternshipController.UpdatePlacement() -> IInternshipService.UpdatePlacementAsync() -> Database.
        /// Validation Details: UpdatePlacementDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.UpdatePlacementAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The placement was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a placement of the seminary.</response>
        /// <response code="422">Not Proposed, or no supervisor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.UpdatePlacement)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.UpdatePlacementSummary, Description = SeminarySwaggerOperationDocs.Internship.UpdatePlacementDescription)]
        public async Task<IActionResult> UpdatePlacement([FromBody] UpdatePlacementDTO input)
        {
            return ApiResultArgs(await service.UpdatePlacementAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the sponsor's approval of the site.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Site Approval.
        /// Request Flow: Client API PUT -> InternshipController.RecordSiteApproval() -> IInternshipService.RecordSiteApprovalAsync() -> Database.
        /// Validation Details: SiteApprovalDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.RecordSiteApprovalAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement and the approval.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The approval was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a placement of the seminary.</response>
        /// <response code="422">The placement is not Proposed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.RecordSiteApproval)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.RecordSiteApprovalSummary, Description = SeminarySwaggerOperationDocs.Internship.RecordSiteApprovalDescription)]
        public async Task<IActionResult> RecordSiteApproval([FromBody] SiteApprovalDTO input)
        {
            return ApiResultArgs(await service.RecordSiteApprovalAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Starts a placement.
        /// </summary>
        /// <remarks>
        /// Purpose: Start Placement.
        /// Request Flow: Client API PUT -> InternshipController.StartPlacement() -> IInternshipService.StartAsync() -> Database.
        /// Validation Details: PlacementRefDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.StartAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The placement was started.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a placement of the seminary.</response>
        /// <response code="422">The placement is not Sponsor Approved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.StartPlacement)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.StartPlacementSummary, Description = SeminarySwaggerOperationDocs.Internship.StartPlacementDescription)]
        public async Task<IActionResult> StartPlacement([FromBody] PlacementRefDTO input)
        {
            return ApiResultArgs(await service.StartAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Confirms a week for the supervisor.
        /// </summary>
        /// <remarks>
        /// Purpose: Confirm Week.
        /// Request Flow: Client API PUT -> InternshipController.ConfirmWeek() -> IInternshipService.ConfirmWeekAsync() -> Database.
        /// Validation Details: ConfirmWeekDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.ConfirmWeekAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement and the weekly log.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The week was confirmed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a weekly log of the placement.</response>
        /// <response code="422">Already confirmed, or the placement is not running.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.ConfirmWeek)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.ConfirmWeekSummary, Description = SeminarySwaggerOperationDocs.Internship.ConfirmWeekDescription)]
        public async Task<IActionResult> ConfirmWeek([FromBody] ConfirmWeekDTO input)
        {
            return ApiResultArgs(await service.ConfirmWeekAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records a supervisor evaluation received outside the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Record Supervisor Evaluation.
        /// Request Flow: Client API PUT -> InternshipController.RecordSupervisorEvaluation() -> IInternshipService.RecordSupervisorEvaluationAsync() -> Database.
        /// Validation Details: SupervisorEvaluationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.RecordSupervisorEvaluationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement and the evaluation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The evaluation was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a placement of the seminary.</response>
        /// <response code="422">The placement is not running, or the evaluation is reviewed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.RecordSupervisorEvaluation)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.RecordSupervisorEvaluationSummary, Description = SeminarySwaggerOperationDocs.Internship.RecordSupervisorEvaluationDescription)]
        public async Task<IActionResult> RecordSupervisorEvaluation([FromBody] SupervisorEvaluationDTO input)
        {
            return ApiResultArgs(await service.RecordSupervisorEvaluationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Marks a placement's final evaluation reviewed.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark Reviewed.
        /// Request Flow: Client API PUT -> InternshipController.ReviewPlacement() -> IInternshipService.ReviewAsync() -> Database.
        /// Validation Details: PlacementReviewDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Internships and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInternshipService.ReviewAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The placement, the comment and whether to attach.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The placement was reviewed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a placement of the seminary.</response>
        /// <response code="422">Not Final Submitted, or no open evaluation to attach it to.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Internships, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.ReviewPlacement)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Internship.ReviewPlacementSummary, Description = SeminarySwaggerOperationDocs.Internship.ReviewPlacementDescription)]
        public async Task<IActionResult> ReviewPlacement([FromBody] PlacementReviewDTO input)
        {
            return ApiResultArgs(await service.ReviewAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
