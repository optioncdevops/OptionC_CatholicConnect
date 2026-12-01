namespace CatholicConnect.ParishAcutis.API.Controllers.Role
{
    /// <summary>
    /// API controller for the Role Details page of the ParishAcutis microservice (menu feature "Role Details"): the roles of the Acutis portal. A role gets its menu and
    /// access rights on the User Rights page and is given to a user on the User Details page. Every action needs a signed-in user with the right on the feature: Read Only may
    /// read, Read/Write may also change.
    /// Service Responsibility:
    /// - IRoleService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Roles)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Role.ControllerDescription)]
    public class RoleController(IRoleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the Role Details page (server-side paging, search and sort).
        /// Request Flow: Client API GET -> RoleController.GetRoleList() -> IRoleService.GetRoleListAsync() -> Database.
        /// Validation Details: RoleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.GetRoleListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of RoleItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRoleList)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Role.GetRoleListSummary, Description = ParishAcutisSwaggerOperationDocs.Role.GetRoleListDescription)]
        public async Task<IActionResult> GetRoleList([FromQuery] RoleQueryDTO query)
        {
            return ApiResultArgs(await service.GetRoleListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Role form.
        /// Request Flow: Client API GET -> RoleController.GetRoleById() -> IRoleService.GetRoleByIdAsync() -> Database.
        /// Validation Details: RoleKeyDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.GetRoleByIdAsync().
        /// Response Details: Standard ResultArgs holding a RoleItemResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The role identifier.</param>
        /// <returns>The role.</returns>
        /// <response code="200">The role.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such role.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRoleById)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Role.GetRoleByIdSummary, Description = ParishAcutisSwaggerOperationDocs.Role.GetRoleByIdDescription)]
        public async Task<IActionResult> GetRoleById([FromQuery] RoleKeyDTO key)
        {
            return ApiResultArgs(await service.GetRoleByIdAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Role form.
        /// Request Flow: Client API POST -> RoleController.SaveRole() -> IRoleService.AddRoleAsync() -> Database.
        /// Validation Details: RoleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.AddRoleAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The role name.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name already exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveRole)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Role.SaveRoleSummary, Description = ParishAcutisSwaggerOperationDocs.Role.SaveRoleDescription)]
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
        /// Purpose: The Save button of the Edit Role form.
        /// Request Flow: Client API PUT -> RoleController.UpdateRole() -> IRoleService.UpdateRoleAsync() -> Database.
        /// Validation Details: RoleUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.UpdateRoleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new name.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the role is a system role.</response>
        /// <response code="404">No such role.</response>
        /// <response code="409">The name already exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateRole)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Role.UpdateRoleSummary, Description = ParishAcutisSwaggerOperationDocs.Role.UpdateRoleDescription)]
        public async Task<IActionResult> UpdateRole([FromBody] RoleUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateRoleAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> RoleController.DeleteRole() -> IRoleService.DeleteRoleAsync() -> Database.
        /// Validation Details: RoleKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRoleService.DeleteRoleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="key">The role identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the role is a system role.</response>
        /// <response code="404">No such role.</response>
        /// <response code="409">Users have the role.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteRole)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Role.DeleteRoleSummary, Description = ParishAcutisSwaggerOperationDocs.Role.DeleteRoleDescription)]
        public async Task<IActionResult> DeleteRole([FromQuery] RoleKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteRoleAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
