namespace CatholicConnect.Parish.API.Controllers.FamilyFormation
{
    /// <summary>
    /// API controller of the Family Formations page of the Parish microservice (menu feature 308, script 857, phase 16 step F): two adult members of different families
    /// form a new family. Parish staff ask (no member consent, F23), the partner parish approves when the new family belongs to the requesting parish and the members
    /// are in two parishes, the destination parish approves and the formation completes (F24); the pickers, the details, the cancel and the rejection. Every action
    /// needs a signed-in user with the right on the feature; a Member (role 10) is refused by the service.
    /// Service Responsibility:
    /// - IFamilyFormationService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.FamilyFormations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyFormation.ControllerDescription)]
    public class FamilyFormationController(IFamilyFormationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests awaiting the parish, or of every request involving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Requests and History tabs of the Family Formations page.
        /// Request Flow: Client API GET -> FamilyFormationController.GetFamilyFormations() -> IFamilyFormationService.GetRequestsAsync() -> Database.
        /// Validation Details: FamilyFormationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyFormationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The list, the status filter, the paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationsSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationsDescription)]
        public async Task<IActionResult> GetFamilyFormations([FromQuery] FamilyFormationQueryDTO query)
        {
            return ApiResultArgs(await service.GetRequestsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a request with its two members and its history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details and approval dialogs.
        /// Request Flow: Client API GET -> FamilyFormationController.GetFamilyFormation() -> IFamilyFormationService.GetRequestAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetRequestAsync().
        /// Response Details: Standard ResultArgs holding a FamilyFormationDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The details.</returns>
        /// <response code="200">The details.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="404">Not a request of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationDescription)]
        public async Task<IActionResult> GetFamilyFormation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRequestAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish who may take part in a formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member pickers of the request form.
        /// Request Flow: Client API GET -> FamilyFormationController.GetFamilyFormationCandidates() -> IFamilyFormationService.GetCandidatesAsync() -> Database.
        /// Validation Details: FamilyFormationPickerQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetCandidatesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyFormationCandidateResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormationCandidates)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationCandidatesSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationCandidatesDescription)]
        public async Task<IActionResult> GetFamilyFormationCandidates([FromQuery] FamilyFormationPickerQueryDTO query)
        {
            return ApiResultArgs(await service.GetCandidatesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the partner parish who may take part in a formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member picker of the other parish on the request form.
        /// Request Flow: Client API POST -> FamilyFormationController.FindFamilyFormationPartnerCandidates() -> IFamilyFormationService.GetPartnerCandidatesAsync() -> Database.
        /// Validation Details: FamilyFormationPartnerCandidateQueryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature (a POST:
        /// only a role that may request a formation sees another parish's members).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetPartnerCandidatesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyFormationCandidateResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The partner parish and the paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.FindFamilyFormationPartnerCandidates)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.FindFamilyFormationPartnerCandidatesSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.FindFamilyFormationPartnerCandidatesDescription)]
        public async Task<IActionResult> FindFamilyFormationPartnerCandidates([FromBody] FamilyFormationPartnerCandidateQueryDTO query)
        {
            return ApiResultArgs(await service.GetPartnerCandidatesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the parishes of every diocese other than the caller's.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the partner parish picker of the request form.
        /// Request Flow: Client API GET -> FamilyFormationController.GetFamilyFormationParishes() -> IFamilyFormationService.GetParishesAsync() -> Database.
        /// Validation Details: FamilyFormationPickerQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetParishesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyFormationParishResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormationParishes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationParishesSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationParishesDescription)]
        public async Task<IActionResult> GetFamilyFormationParishes([FromQuery] FamilyFormationPickerQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active households of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the optional household picker of the destination's approval dialog.
        /// Request Flow: Client API GET -> FamilyFormationController.GetFamilyFormationHouseholds() -> IFamilyFormationService.GetHouseholdsAsync() -> Database.
        /// Validation Details: FamilyFormationPickerQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetHouseholdsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyFormationHouseholdResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormationHouseholds)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationHouseholdsSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationHouseholdsDescription)]
        public async Task<IActionResult> GetFamilyFormationHouseholds([FromQuery] FamilyFormationPickerQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseholdsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the request form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the relationship, country and state selects of the request form and its address defaults.
        /// Request Flow: Client API GET -> FamilyFormationController.GetFamilyFormationOptions() -> IFamilyFormationService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a FamilyFormationOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyFormationOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationOptionsSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.GetFamilyFormationOptionsDescription)]
        public async Task<IActionResult> GetFamilyFormationOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family formation request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request button of the request form.
        /// Request Flow: Client API POST -> FamilyFormationController.SaveFamilyFormation() -> IFamilyFormationService.AddRequestAsync() -> Database.
        /// Validation Details: FamilyFormationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.AddRequestAsync().
        /// Response Details: Standard ResultArgs holding the new request identifier with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The two members, their relationships, the head, the destination and the new family's details.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="409">A member already has an active formation or transfer request.</response>
        /// <response code="422">A member, the relationships, the head or the destination is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveFamilyFormation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.SaveFamilyFormationSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.SaveFamilyFormationDescription)]
        public async Task<IActionResult> SaveFamilyFormation([FromBody] FamilyFormationDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Request action.
        /// Request Flow: Client API PUT -> FamilyFormationController.CancelFamilyFormation() -> IFamilyFormationService.CancelRequestAsync() -> Database.
        /// Validation Details: FamilyFormationItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.CancelRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Canceled.</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="404">Not a request of the parish.</response>
        /// <response code="409">No longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.CancelFamilyFormation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.CancelFamilyFormationSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.CancelFamilyFormationDescription)]
        public async Task<IActionResult> CancelFamilyFormation([FromBody] FamilyFormationItemDTO input)
        {
            return ApiResultArgs(await service.CancelRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Approves a request; the destination parish's approval completes the formation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action.
        /// Request Flow: Client API PUT -> FamilyFormationController.ApproveFamilyFormation() -> IFamilyFormationService.ApproveRequestAsync() -> Database.
        /// Validation Details: FamilyFormationApprovalDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.ApproveRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The request, the note, the new family's code and the household.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved (or completed).</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="404">Not the parish's turn.</response>
        /// <response code="409">Not pending, an active request, a leaving head, or a code clash.</response>
        /// <response code="422">A member changed, a manual family code is missing, or the household is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveFamilyFormation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.ApproveFamilyFormationSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.ApproveFamilyFormationDescription)]
        public async Task<IActionResult> ApproveFamilyFormation([FromBody] FamilyFormationApprovalDTO input)
        {
            return ApiResultArgs(await service.ApproveRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a request (the parish whose turn it is).
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action.
        /// Request Flow: Client API PUT -> FamilyFormationController.RejectFamilyFormation() -> IFamilyFormationService.RejectRequestAsync() -> Database.
        /// Validation Details: FamilyFormationRejectDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyFormationService.RejectRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No right on the feature (Read/Write for a change), or a Member.</response>
        /// <response code="404">Not the parish's turn.</response>
        /// <response code="409">No longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectFamilyFormation)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyFormation.RejectFamilyFormationSummary, Description = ParishSwaggerOperationDocs.FamilyFormation.RejectFamilyFormationDescription)]
        public async Task<IActionResult> RejectFamilyFormation([FromBody] FamilyFormationRejectDTO input)
        {
            return ApiResultArgs(await service.RejectRequestAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
