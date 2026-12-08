namespace CatholicConnect.Institution.API.Controllers.StaffExit
{
    /// <summary>
    /// API controller of the Exit tab of Staff Details in the Institution portal (Institutions phase IN5). Every action needs an Institution token for an institution and the
    /// Staff right (feature 3; GET needs View or Manage, any other verb needs Manage); the institution and the caller come from the token, never from the request.
    /// Service Responsibility:
    /// - IStaffExitService reads and records the exit of a person (recording ends every current staff row of the person and switches the login off) and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.StaffExit.ControllerDescription)]
    public class StaffExitController(IStaffExitService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the newest exit of the person of a staff row and the person's current state here.
        /// </summary>
        /// <remarks>
        /// Purpose: The Exit tab of Staff Details.
        /// Request Flow: Client API GET -> StaffExitController.GetStaffExit() -> IStaffExitService.GetAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffExitService.GetAsync().
        /// Response Details: Standard ResultArgs holding a StaffExitResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The exit.</returns>
        /// <response code="200">The exit (Id null when none yet).</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffExit)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffExit.GetStaffExitSummary, Description = InstitutionSwaggerOperationDocs.StaffExit.GetStaffExitDescription)]
        public async Task<IActionResult> GetStaffExit([FromQuery] int staffId)
        {
            return ApiResultArgs(await service.GetAsync(staffId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active exit reasons.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reason list of the Exit tab.
        /// Request Flow: Client API GET -> StaffExitController.GetExitReasons() -> IStaffExitService.GetReasonsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffExitService.GetReasonsAsync().
        /// Response Details: Standard ResultArgs holding a list of StaffTrackingOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The reasons.</returns>
        /// <response code="200">The reasons.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetExitReasons)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffExit.GetExitReasonsSummary, Description = InstitutionSwaggerOperationDocs.StaffExit.GetExitReasonsDescription)]
        public async Task<IActionResult> GetExitReasons()
        {
            return ApiResultArgs(await service.GetReasonsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an exit: ends every current staff row of the person and switches the login off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Exit button of the Exit tab.
        /// Request Flow: Client API POST -> StaffExitController.SaveStaffExit() -> IStaffExitService.AddAsync() -> Database.
        /// Validation Details: StaffExitDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffExitService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The staff row, the date and the fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body, the reason or the date is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff, or the person is the Admin or can sign in and the caller is not the Admin.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="409">A congregation row, the person has already left, or no active Admin would remain.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveStaffExit)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffExit.SaveStaffExitSummary, Description = InstitutionSwaggerOperationDocs.StaffExit.SaveStaffExitDescription)]
        public async Task<IActionResult> SaveStaffExit([FromBody] StaffExitDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reason, the rehire flag and the note of an exit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a recorded exit.
        /// Request Flow: Client API PUT -> StaffExitController.UpdateStaffExit() -> IStaffExitService.UpdateAsync() -> Database.
        /// Validation Details: StaffExitUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffExitService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The exit and the fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body or the reason is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff, or the exit of an Admin or of a person with a login and the caller is not the Admin.</response>
        /// <response code="404">Not an exit of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateStaffExit)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffExit.UpdateStaffExitSummary, Description = InstitutionSwaggerOperationDocs.StaffExit.UpdateStaffExitDescription)]
        public async Task<IActionResult> UpdateStaffExit([FromBody] StaffExitUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
