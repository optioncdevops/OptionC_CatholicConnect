namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the worship roles of the Parish microservice (the Teams and Roles page's right, feature 60): the roles team members hold, unique per
    /// parish (T-1 fixed) and unrelated to the sign-in roles. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write
    /// may also change.
    /// Service Responsibility:
    /// - IWorshipRoleService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.TeamsAndRoles)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipRole.ControllerDescription)]
    public class WorshipRoleController(IWorshipRoleService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the worship roles of the parish with their usage.
        /// </summary>
        /// <remarks>
        /// Purpose: The Roles grid of the Teams and Roles page.
        /// Request Flow: Client API GET -> WorshipRoleController.GetWorshipRoles() -> IWorshipRoleService.GetRolesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipRoleService.GetRolesAsync().
        /// Response Details: Standard ResultArgs holding the roles with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetWorshipRoles)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipRole.GetWorshipRolesSummary, Description = ParishSwaggerOperationDocs.WorshipRole.GetWorshipRolesDescription)]
        public async Task<IActionResult> GetWorshipRoles()
        {
            return ApiResultArgs(await service.GetRolesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or renames a worship role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the role dialog (the legacy saved both with one action).
        /// Request Flow: Client API POST -> WorshipRoleController.SaveWorshipRole() -> IWorshipRoleService.SaveRoleAsync() -> Database.
        /// Validation Details: WorshipRoleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipRoleService.SaveRoleAsync().
        /// Response Details: Standard ResultArgs with status 201 (an add, with the id) or 200 (a rename), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Renamed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">The name is missing or too long.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such role of the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveWorshipRole)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipRole.SaveWorshipRoleSummary, Description = ParishSwaggerOperationDocs.WorshipRole.SaveWorshipRoleDescription)]
        public async Task<IActionResult> SaveWorshipRole([FromBody] WorshipRoleDTO input)
        {
            return ApiResultArgs(await service.SaveRoleAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a worship role.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Roles grid.
        /// Request Flow: Client API DELETE -> WorshipRoleController.DeleteWorshipRole() -> IWorshipRoleService.DeleteRoleAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IWorshipRoleService.DeleteRoleAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such role of the parish.</response>
        /// <response code="409">A member of a team uses the role.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteWorshipRole)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.WorshipRole.DeleteWorshipRoleSummary, Description = ParishSwaggerOperationDocs.WorshipRole.DeleteWorshipRoleDescription)]
        public async Task<IActionResult> DeleteWorshipRole([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteRoleAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
