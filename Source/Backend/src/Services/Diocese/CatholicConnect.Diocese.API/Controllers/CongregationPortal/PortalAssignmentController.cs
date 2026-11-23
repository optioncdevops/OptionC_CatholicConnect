namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the assignments of the Congregation portal (Religious Congregations RC7, decision RC19). Every action needs a Congregation token and an active
    /// congregation account, checked fresh by CongregationAccessFilter; the scope comes from the token. A Local Superior reads the assignments of the current residents;
    /// every write and the target options are a Provincial's (403 for a Local Superior). Kinds 3, 4 and 5 start Pending until the diocese approves them (RC8).
    /// Service Responsibility:
    /// - IPortalAssignmentService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalAssignment.ControllerDescription)]
    public class PortalAssignmentController(IPortalAssignmentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments page and the tab of Member Details.
        /// Request Flow: Client API GET -> PortalAssignmentController.GetAssignments() -> IPortalAssignmentService.GetAssignmentListAsync() -> Database.
        /// Validation Details: PortalAssignmentQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.GetAssignmentListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalAssignmentResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssignments)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.GetAssignmentsSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.GetAssignmentsDescription)]
        public async Task<IActionResult> GetAssignments([FromQuery] PortalAssignmentQueryDTO query)
        {
            return ApiResultArgs(await service.GetAssignmentListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Assignment dialog.
        /// Request Flow: Client API GET -> PortalAssignmentController.GetAssignment() -> IPortalAssignmentService.GetAssignmentByIdAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.GetAssignmentByIdAsync().
        /// Response Details: Standard ResultArgs holding a PortalAssignmentResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The assignment.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such assignment in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssignment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.GetAssignmentSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.GetAssignmentDescription)]
        public async Task<IActionResult> GetAssignment([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAssignmentByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the targets, roles and countries of a kind for a presence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the assignment dialog.
        /// Request Flow: Client API GET -> PortalAssignmentController.GetTargetOptions() -> IPortalAssignmentService.GetTargetOptionsAsync() -> Database.
        /// Validation Details: CongregationAssignmentTargetQueryDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.GetTargetOptionsAsync().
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
        [ActionName(ApiActionName.Diocese.GetTargetOptions)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.GetTargetOptionsSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.GetTargetOptionsDescription)]
        public async Task<IActionResult> GetTargetOptions([FromQuery] CongregationAssignmentTargetQueryDTO query)
        {
            return ApiResultArgs(await service.GetTargetOptionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Assignment dialog.
        /// Request Flow: Client API POST -> PortalAssignmentController.SaveAssignment() -> IPortalAssignmentService.AddAssignmentAsync() -> Database.
        /// Validation Details: CongregationAssignmentDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.AddAssignmentAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created (kinds 3 to 5: Pending).</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="409">The member already has a current residence.</response>
        /// <response code="422">The place or the role is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAssignment)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.SaveAssignmentSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.SaveAssignmentDescription)]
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
        /// Request Flow: Client API PUT -> PortalAssignmentController.UpdateAssignment() -> IPortalAssignmentService.UpdateAssignmentAsync() -> Database.
        /// Validation Details: CongregationAssignmentUpdateDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.UpdateAssignmentAsync().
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
        [ActionName(ApiActionName.Diocese.UpdateAssignment)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.UpdateAssignmentSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.UpdateAssignmentDescription)]
        public async Task<IActionResult> UpdateAssignment([FromBody] CongregationAssignmentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAssignmentAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Ends an assignment in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Assignment dialog.
        /// Request Flow: Client API PUT -> PortalAssignmentController.EndAssignment() -> IPortalAssignmentService.EndAssignmentAsync() -> Database.
        /// Validation Details: CongregationAssignmentEndDTOValidator runs before the action; CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.EndAssignmentAsync().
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
        [ActionName(ApiActionName.Diocese.EndAssignment)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.EndAssignmentSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.EndAssignmentDescription)]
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
        /// Request Flow: Client API DELETE -> PortalAssignmentController.DeleteAssignment() -> IPortalAssignmentService.DeleteAssignmentAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAssignmentService.DeleteAssignmentAsync().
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
        [ActionName(ApiActionName.Diocese.DeleteAssignment)]
        [CongregationAccess(CongregationPortalRole.Provincial)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAssignment.DeleteAssignmentSummary, Description = DioceseSwaggerOperationDocs.PortalAssignment.DeleteAssignmentDescription)]
        public async Task<IActionResult> DeleteAssignment([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAssignmentAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
