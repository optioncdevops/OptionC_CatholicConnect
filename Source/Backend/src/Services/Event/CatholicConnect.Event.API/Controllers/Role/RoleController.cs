namespace CatholicConnect.Event.API.Controllers.Role
{
    /// <summary>
    /// API controller for the roles of the signed-in user's organisation: list, form, pick list, add, rename and delete. Every action needs a signed-in user with the right on the
    /// Roles feature: Read Only may read, Read/Write may also change. The pick list is the one exception: it needs the right on the Users feature, whose form shows it.
    /// Service Responsibility:
    /// - IRoleService applies the business rules and returns ResultArgs; the organisation and the caller are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Roles)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Role.ControllerDescription)]
    public class RoleController(IRoleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Roles list.
        /// Request Flow: Client API GET -> RoleController.GetRoles() -> IRoleService.GetRoleListAsync() -> Database.
        /// Validation Details: RoleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Roles feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.GetRoleListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of OrganizationRoleResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Roles feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRoles)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Role.GetRolesSummary, Description = EventSwaggerOperationDocs.Role.GetRolesDescription)]
        public async Task<IActionResult> GetRoles([FromQuery] RoleQueryDTO query)
        {
            return ApiResultArgs(await service.GetRoleListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> RoleController.GetRoleById() -> IRoleService.GetRoleByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Roles feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.GetRoleByIdAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationRoleResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The role.</returns>
        /// <response code="200">The role.</response>
        /// <response code="400">The identifier is below 1.</response>
        /// <response code="403">No right on the Roles feature.</response>
        /// <response code="404">No such role in the organization.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetRoleById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Role.GetRoleByIdSummary, Description = EventSwaggerOperationDocs.Role.GetRoleByIdDescription)]
        public async Task<IActionResult> GetRoleById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRoleByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns every role of the organisation for a pick list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role field of the user form.
        /// Request Flow: Client API GET -> RoleController.GetRoleOptions() -> IRoleService.GetRoleOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Users feature (the action's own attribute replaces the controller's), because the user form needs the list.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.GetRoleOptionsAsync().
        /// Response Details: Standard ResultArgs holding the roles with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="403">No right on the Users feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(EventFeature.Users)]
        [ActionName(ApiActionName.Event.GetRoleOptions)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Role.GetRoleOptionsSummary, Description = EventSwaggerOperationDocs.Role.GetRoleOptionsDescription)]
        public async Task<IActionResult> GetRoleOptions()
        {
            return ApiResultArgs(await service.GetRoleOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> RoleController.SaveRole() -> IRoleService.AddRoleAsync() -> Database.
        /// Validation Details: RoleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Roles feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.AddRoleAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>The new role identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Roles feature.</response>
        /// <response code="409">A role of the organization already has this name.</response>
        /// <response code="422">The name cannot be saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveRole)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Role.SaveRoleSummary, Description = EventSwaggerOperationDocs.Role.SaveRoleDescription)]
        public async Task<IActionResult> SaveRole([FromBody] RoleDTO input)
        {
            return ApiResultArgs(await service.AddRoleAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> RoleController.UpdateRole() -> IRoleService.UpdateRoleAsync() -> Database.
        /// Validation Details: RoleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Roles feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.UpdateRoleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The new name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values or the identifier are invalid.</response>
        /// <response code="403">No Read/Write right on the Roles feature, or the role is the built-in Event Manager role.</response>
        /// <response code="404">No such role in the organization.</response>
        /// <response code="409">A role of the organization already has this name.</response>
        /// <response code="422">The name cannot be saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateRole)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Role.UpdateRoleSummary, Description = EventSwaggerOperationDocs.Role.UpdateRoleDescription)]
        public async Task<IActionResult> UpdateRole([FromQuery] int id, [FromBody] RoleDTO input)
        {
            return ApiResultArgs(await service.UpdateRoleAsync(id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a role.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a role.
        /// Request Flow: Client API DELETE -> RoleController.DeleteRole() -> IRoleService.DeleteRoleAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Roles feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.DeleteRoleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The identifier is below 1.</response>
        /// <response code="403">No Read/Write right on the Roles feature, or the role is the built-in Event Manager role.</response>
        /// <response code="404">No such role in the organization.</response>
        /// <response code="409">Staff still hold the role.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteRole)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Role.DeleteRoleSummary, Description = EventSwaggerOperationDocs.Role.DeleteRoleDescription)]
        public async Task<IActionResult> DeleteRole([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteRoleAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
