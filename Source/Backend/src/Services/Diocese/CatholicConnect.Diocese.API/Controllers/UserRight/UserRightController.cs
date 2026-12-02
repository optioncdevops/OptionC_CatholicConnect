namespace CatholicConnect.Diocese.API.Controllers.UserRight
{
    /// <summary>
    /// API controller for the User Rights screen of the Diocese microservice (menu feature "User Rights"): the rights of the roles in the signed-in user's diocese.
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also save.
    /// Service Responsibility:
    /// - IUserRightService applies the business rules and returns ResultArgs; the diocese, the creator and the updater are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.UserRights)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.UserRight.ControllerDescription)]
    public class UserRightController(IUserRightService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles the signed-in user's diocese can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: Client API GET -> UserRightController.GetRightRoles() -> IUserRightService.GetRightRoleListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.GetRightRoleListAsync().
        /// Response Details: Standard ResultArgs holding a list of UserRightOptionResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetRightRoles)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.UserRight.GetRightRolesSummary, Description = DioceseSwaggerOperationDocs.UserRight.GetRightRolesDescription)]
        public async Task<IActionResult> GetRightRoles()
        {
            return ApiResultArgs(await service.GetRightRoleListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the feature tree of the Diocese menu with the effective access of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: Client API GET -> UserRightController.GetRights() -> IUserRightService.GetRightsAsync() -> Database.
        /// Validation Details: UserRightScopeDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.GetRightsAsync().
        /// Response Details: Standard ResultArgs holding a UserRightsResult with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>The tree.</returns>
        /// <response code="200">The tree.</response>
        /// <response code="400">The role is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="422">The role is not one the diocese can edit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetRights)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.UserRight.GetRightsSummary, Description = DioceseSwaggerOperationDocs.UserRight.GetRightsDescription)]
        public async Task<IActionResult> GetRights([FromQuery] UserRightScopeDTO query)
        {
            return ApiResultArgs(await service.GetRightsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: Client API PUT -> UserRightController.SaveRights() -> IUserRightService.SaveRightsAsync() -> Database.
        /// Validation Details: UserRightDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.SaveRightsAsync().
        /// Response Details: Standard ResultArgs holding the number of rights changed with status 200, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The role and the rights.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the role is a system role (common to every diocese, changed only in the Acutis portal).</response>
        /// <response code="409">The save would take away the User Rights access of the signed-in user or of the Admin role.</response>
        /// <response code="422">The role, a feature or an access right is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveRights)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.UserRight.SaveRightsSummary, Description = DioceseSwaggerOperationDocs.UserRight.SaveRightsDescription)]
        public async Task<IActionResult> SaveRights([FromBody] UserRightDTO input)
        {
            return ApiResultArgs(await service.SaveRightsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
