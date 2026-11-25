namespace CatholicConnect.Event.API.Controllers.RoleRight
{
    /// <summary>
    /// API controller for the role rights: which pages of the Event portal a role cannot open, may only read or may also change. Every action needs a signed-in user with the right on the
    /// Role Rights feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IRoleRightService applies the business rules and returns ResultArgs; the organisation is the signed-in user's.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.RoleRights)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.RoleRight.ControllerDescription)]
    public class RoleRightController(IRoleRightService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles whose page rights can be edited.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role picker of the Role Rights page.
        /// Request Flow: Client API GET -> RoleRightController.GetRoleRightRoles() -> IRoleRightService.GetRoleRightRolesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Role Rights feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleRightService.GetRoleRightRolesAsync().
        /// Response Details: Standard ResultArgs holding the roles with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="403">No right on the Role Rights feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRoleRightRoles)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.RoleRight.GetRoleRightRolesSummary, Description = EventSwaggerOperationDocs.RoleRight.GetRoleRightRolesDescription)]
        public async Task<IActionResult> GetRoleRightRoles()
        {
            return ApiResultArgs(await service.GetRoleRightRolesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns every page with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Role Rights page.
        /// Request Flow: Client API GET -> RoleRightController.GetRoleRights() -> IRoleRightService.GetRoleRightsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Role Rights feature; RoleRightQueryDTOValidator checks the role.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleRightService.GetRoleRightsAsync().
        /// Response Details: Standard ResultArgs holding the pages with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>The pages with their access.</returns>
        /// <response code="200">The pages.</response>
        /// <response code="403">No right on the Role Rights feature.</response>
        /// <response code="404">The role cannot be edited.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRoleRights)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.RoleRight.GetRoleRightsSummary, Description = EventSwaggerOperationDocs.RoleRight.GetRoleRightsDescription)]
        public async Task<IActionResult> GetRoleRights([FromQuery] RoleRightQueryDTO query)
        {
            return ApiResultArgs(await service.GetRoleRightsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the page rights of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Role Rights page.
        /// Request Flow: Client API PUT -> RoleRightController.UpdateRoleRights() -> IRoleRightService.UpdateRoleRightsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Role Rights feature; RoleRightDTOValidator checks the body.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleRightService.UpdateRoleRightsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The role and its page rights.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="403">No Read/Write right on the Role Rights feature, or the user's own role would lose it.</response>
        /// <response code="404">The role cannot be edited.</response>
        /// <response code="422">A page does not exist or is a section header.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateRoleRights)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.RoleRight.UpdateRoleRightsSummary, Description = EventSwaggerOperationDocs.RoleRight.UpdateRoleRightsDescription)]
        public async Task<IActionResult> UpdateRoleRights([FromBody] RoleRightDTO input)
        {
            return ApiResultArgs(await service.UpdateRoleRightsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
