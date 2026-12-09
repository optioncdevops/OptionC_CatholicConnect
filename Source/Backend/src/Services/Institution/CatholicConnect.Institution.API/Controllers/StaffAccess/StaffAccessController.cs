namespace CatholicConnect.Institution.API.Controllers.StaffAccess
{
    /// <summary>
    /// API controller of the Access tab of a staff person (decision IN9; Institutions phase IN3 item IN3-6). Every action needs an Institution token for an institution and
    /// the Staff right (FeatureAccessFilter), and the caller must be the Institution Admin (the service and the procedure check it).
    /// Service Responsibility:
    /// - IStaffAccessService reads and saves Institution.UserModuleAccess of the person's login and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.StaffAccess.ControllerDescription)]
    public class StaffAccessController(IStaffAccessService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the access of a staff person on each grantable module.
        /// </summary>
        /// <remarks>
        /// Purpose: The Access tab.
        /// Request Flow: Client API GET -> StaffAccessController.GetStaffAccess() -> IStaffAccessService.GetStaffAccessAsync() -> Database.
        /// Validation Details: StaffAccessQueryDTOValidator runs before the action; FeatureAccessFilter checks the Staff right first; the service checks the Admin role.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffAccessService.GetStaffAccessAsync().
        /// Response Details: Standard ResultArgs holding a StaffAccessResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The staff row.</param>
        /// <returns>The access.</returns>
        /// <response code="200">The access.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">Not the Institution Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="422">The person cannot sign in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffAccess)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffAccess.GetStaffAccessSummary, Description = InstitutionSwaggerOperationDocs.StaffAccess.GetStaffAccessDescription)]
        public async Task<IActionResult> GetStaffAccess([FromQuery] StaffAccessQueryDTO query)
        {
            return ApiResultArgs(await service.GetStaffAccessAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the access of a staff person on the grantable modules.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Access tab.
        /// Request Flow: Client API PUT -> StaffAccessController.SaveStaffAccess() -> IStaffAccessService.SaveStaffAccessAsync() -> Database.
        /// Validation Details: StaffAccessDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first; the service checks the Admin role.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffAccessService.SaveStaffAccessAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The staff row and the access per module.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">Not the Institution Admin.</response>
        /// <response code="404">No such row in the institution.</response>
        /// <response code="422">The person cannot sign in, or is an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.SaveStaffAccess)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffAccess.SaveStaffAccessSummary, Description = InstitutionSwaggerOperationDocs.StaffAccess.SaveStaffAccessDescription)]
        public async Task<IActionResult> SaveStaffAccess([FromBody] StaffAccessDTO input)
        {
            return ApiResultArgs(await service.SaveStaffAccessAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
