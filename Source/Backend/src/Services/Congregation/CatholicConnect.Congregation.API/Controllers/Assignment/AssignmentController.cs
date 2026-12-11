namespace CatholicConnect.Congregation.API.Controllers.Assignment
{
    /// <summary>
    /// API controller of the assignments of the Congregation portal (Religious Congregations RC7, decision RC19). Every action needs a Congregation token and an active
    /// congregation account, checked fresh by FeatureAccessFilter; the scope comes from the token. A Local Superior reads the assignments of the current residents;
    /// every write and the target and job role options are a Provincial's (403 for a Local Superior). Kinds 4 and 5, and kind 2 Institution unless the institution is the
    /// congregation's own, start Pending until the diocese approves them (RC8, script 641).
    /// Service Responsibility:
    /// - IAssignmentService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Assignments)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Assignment.ControllerDescription)]
    public class AssignmentController(IAssignmentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments page and the tab of Member Details.
        /// Request Flow: Client API GET -> AssignmentController.GetAssignments() -> IAssignmentService.GetAssignmentListAsync() -> Database.
        /// Validation Details: AssignmentQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.GetAssignmentListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AssignmentResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAssignments)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.GetAssignmentsSummary, Description = CongregationSwaggerOperationDocs.Assignment.GetAssignmentsDescription)]
        public async Task<IActionResult> GetAssignments([FromQuery] AssignmentQueryDTO query)
        {
            return ApiResultArgs(await service.GetAssignmentListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Assignment dialog.
        /// Request Flow: Client API GET -> AssignmentController.GetAssignment() -> IAssignmentService.GetAssignmentByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.GetAssignmentByIdAsync().
        /// Response Details: Standard ResultArgs holding a AssignmentResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The assignment.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such assignment in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAssignment)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.GetAssignmentSummary, Description = CongregationSwaggerOperationDocs.Assignment.GetAssignmentDescription)]
        public async Task<IActionResult> GetAssignment([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAssignmentByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the targets, roles and countries of a kind for a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the assignment dialog.
        /// Request Flow: Client API GET -> AssignmentController.GetTargetOptions() -> IAssignmentService.GetTargetOptionsAsync() -> Database.
        /// Validation Details: CongregationAssignmentTargetQueryDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.GetTargetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a CongregationAssignmentOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, the kind and the name prefix.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetTargetOptions)]
        [FeatureAccess(CongregationFeature.Assignments, ProvincialOnly = true)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.GetTargetOptionsSummary, Description = CongregationSwaggerOperationDocs.Assignment.GetTargetOptionsDescription)]
        public async Task<IActionResult> GetTargetOptions([FromQuery] CongregationAssignmentTargetQueryDTO query)
        {
            return ApiResultArgs(await service.GetTargetOptionsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active job roles of one institution of the diocese of a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of the assignment dialog (kind 2 Institution, IN32).
        /// Request Flow: Client API GET -> AssignmentController.GetJobRoleOptions() -> IAssignmentService.GetJobRoleOptionsAsync() -> Database.
        /// Validation Details: CongregationAssignmentJobRoleQueryDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.GetJobRoleOptionsAsync().
        /// Response Details: Standard ResultArgs holding a list of CongregationLookupOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The job roles.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetJobRoleOptions)]
        [FeatureAccess(CongregationFeature.Assignments, ProvincialOnly = true)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.GetJobRoleOptionsSummary, Description = CongregationSwaggerOperationDocs.Assignment.GetJobRoleOptionsDescription)]
        public async Task<IActionResult> GetJobRoleOptions([FromQuery] CongregationAssignmentJobRoleQueryDTO query)
        {
            return ApiResultArgs(await service.GetJobRoleOptionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Assignment dialog.
        /// Request Flow: Client API POST -> AssignmentController.SaveAssignment() -> IAssignmentService.AddAssignmentAsync() -> Database.
        /// Validation Details: CongregationAssignmentDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.AddAssignmentAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created (kinds 4 and 5, and kind 2 for an institution of another owner: Pending).</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="409">The member already has a current residence.</response>
        /// <response code="422">The place or the role is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Congregation.SaveAssignment)]
        [FeatureAccess(CongregationFeature.Assignments, ProvincialOnly = true)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.SaveAssignmentSummary, Description = CongregationSwaggerOperationDocs.Assignment.SaveAssignmentDescription)]
        public async Task<IActionResult> SaveAssignment([FromBody] CongregationAssignmentDTO input)
        {
            return ApiResultArgs(await service.AddAssignmentAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Assignment dialog.
        /// Request Flow: Client API PUT -> AssignmentController.UpdateAssignment() -> IAssignmentService.UpdateAssignmentAsync() -> Database.
        /// Validation Details: CongregationAssignmentUpdateDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.UpdateAssignmentAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The assignment and its new fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such assignment in scope.</response>
        /// <response code="409">The member already has a current residence.</response>
        /// <response code="422">The place or the role is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.UpdateAssignment)]
        [FeatureAccess(CongregationFeature.Assignments, ProvincialOnly = true)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.UpdateAssignmentSummary, Description = CongregationSwaggerOperationDocs.Assignment.UpdateAssignmentDescription)]
        public async Task<IActionResult> UpdateAssignment([FromBody] CongregationAssignmentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAssignmentAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Ends an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Assignment dialog.
        /// Request Flow: Client API PUT -> AssignmentController.EndAssignment() -> IAssignmentService.EndAssignmentAsync() -> Database.
        /// Validation Details: CongregationAssignmentEndDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.EndAssignmentAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The assignment and the end date.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Ended.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such assignment in scope.</response>
        /// <response code="409">The assignment has already ended.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.EndAssignment)]
        [FeatureAccess(CongregationFeature.Assignments, ProvincialOnly = true)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.EndAssignmentSummary, Description = CongregationSwaggerOperationDocs.Assignment.EndAssignmentDescription)]
        public async Task<IActionResult> EndAssignment([FromBody] CongregationAssignmentEndDTO input)
        {
            return ApiResultArgs(await service.EndAssignmentAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the assignment rows.
        /// Request Flow: Client API DELETE -> AssignmentController.DeleteAssignment() -> IAssignmentService.DeleteAssignmentAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssignmentService.DeleteAssignmentAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such assignment in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Congregation.DeleteAssignment)]
        [FeatureAccess(CongregationFeature.Assignments, ProvincialOnly = true)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Assignment.DeleteAssignmentSummary, Description = CongregationSwaggerOperationDocs.Assignment.DeleteAssignmentDescription)]
        public async Task<IActionResult> DeleteAssignment([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAssignmentAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
