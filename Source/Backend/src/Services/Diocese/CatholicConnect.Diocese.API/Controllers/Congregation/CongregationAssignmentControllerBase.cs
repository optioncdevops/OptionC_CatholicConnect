namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the assignment controllers of the Religious Men and Religious Women Congregations menus (decisions RC7 and RC11). Each derived controller
    /// fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationAssignmentService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation assignment service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationAssignmentControllerBase(ICongregationAssignmentService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments of a congregation (every member) or of one member, of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments tab of Congregation Details and of Member Details.
        /// Request Flow: Client API GET -> {Men|Women}CongregationAssignmentController.GetAssignments() -> ICongregationAssignmentService.GetListAsync() -> Database.
        /// Validation Details: CongregationAssignmentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAssignmentListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence or the member, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssignments)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.GetAssignmentsSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.GetAssignmentsDescription)]
        public async Task<IActionResult> GetAssignments([FromQuery] CongregationAssignmentQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one assignment of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Assignment dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationAssignmentController.GetAssignment() -> ICongregationAssignmentService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.GetByIdAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationAssignmentDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The assignment.</returns>
        /// <response code="200">The assignment.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such assignment of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssignment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.GetAssignmentSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.GetAssignmentDescription)]
        public async Task<IActionResult> GetAssignment([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the targets, the roles and (kind 6) the countries of one assignment kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The kind-driven Place, Role and Country selects of the assignment dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationAssignmentController.GetTargetOptions() -> ICongregationAssignmentService.GetTargetOptionsAsync() -> Database.
        /// Validation Details: CongregationAssignmentTargetQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.GetTargetOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationAssignmentOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, the kind and the search text.</param>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetTargetOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.GetTargetOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.GetTargetOptionsDescription)]
        public async Task<IActionResult> GetTargetOptions([FromQuery] CongregationAssignmentTargetQueryDTO query)
        {
            return ApiResultArgs(await service.GetTargetOptionsAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active job roles of one institution of the signed-in user's diocese for an assignment of kind Institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of the assignment dialog, filled when an institution is chosen (IN32).
        /// Request Flow: Client API GET -> {Men|Women}CongregationAssignmentController.GetJobRoleOptions() -> ICongregationAssignmentService.GetJobRoleOptionsAsync() -> Database.
        /// Validation Details: CongregationAssignmentJobRoleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.GetJobRoleOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationLookupOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>The job roles.</returns>
        /// <response code="200">The job roles.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetJobRoleOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.GetJobRoleOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.GetJobRoleOptionsDescription)]
        public async Task<IActionResult> GetJobRoleOptions([FromQuery] CongregationAssignmentJobRoleQueryDTO query)
        {
            return ApiResultArgs(await service.GetJobRoleOptionsAsync(type, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Assignment dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationAssignmentController.SaveAssignment() -> ICongregationAssignmentService.AddAsync() -> Database.
        /// Validation Details: CongregationAssignmentDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such member of the type in the diocese.</response>
        /// <response code="409">The member already has a current residence, or already holds the job role in the institution.</response>
        /// <response code="422">The place, the role or the job role is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAssignment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.SaveAssignmentSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.SaveAssignmentDescription)]
        public async Task<IActionResult> SaveAssignment([FromBody] CongregationAssignmentDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Assignment dialog.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationAssignmentController.UpdateAssignment() -> ICongregationAssignmentService.UpdateAsync() -> Database.
        /// Validation Details: CongregationAssignmentUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The assignment and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such assignment of the type in the diocese.</response>
        /// <response code="409">The member already has a current residence, or already holds the job role in the institution.</response>
        /// <response code="422">The place, the role or the job role is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateAssignment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.UpdateAssignmentSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.UpdateAssignmentDescription)]
        public async Task<IActionResult> UpdateAssignment([FromBody] CongregationAssignmentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Ends an assignment of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the End Assignment dialog (the row stays, its end date is set).
        /// Request Flow: Client API PUT -> {Men|Women}CongregationAssignmentController.EndAssignment() -> ICongregationAssignmentService.EndAsync() -> Database.
        /// Validation Details: CongregationAssignmentEndDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.EndAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The assignment and its end date.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Ended.</response>
        /// <response code="400">The end date is missing, in the future or before the start.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such assignment of the type in the diocese.</response>
        /// <response code="409">The assignment has already ended.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.EndAssignment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.EndAssignmentSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.EndAssignmentDescription)]
        public async Task<IActionResult> EndAssignment([FromBody] CongregationAssignmentEndDTO input)
        {
            return ApiResultArgs(await service.EndAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Assignments tabs (an assignment entered by mistake).
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationAssignmentController.DeleteAssignment() -> ICongregationAssignmentService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAssignmentService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such assignment of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteAssignment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAssignment.DeleteAssignmentSummary, Description = DioceseSwaggerOperationDocs.CongregationAssignment.DeleteAssignmentDescription)]
        public async Task<IActionResult> DeleteAssignment([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
