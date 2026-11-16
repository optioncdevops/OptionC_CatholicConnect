namespace CatholicConnect.ParishAcutis.API.Controllers.UserRight
{
    /// <summary>
    /// API controller for the User Rights screen of the ParishAcutis microservice (menu feature "User Rights"): the rights of the Acutis, Diocese and Parish portals.
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also save.
    /// Service Responsibility:
    /// - IUserRightService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.UserRights)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.UserRight.ControllerDescription)]
    public class UserRightController(IUserRightService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles of a portal that the screen can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: Client API GET -> UserRightController.GetRightRoles() -> IUserRightService.GetRightRoleListAsync() -> Database.
        /// Validation Details: UserRightPortalDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.GetRightRoleListAsync().
        /// Response Details: Standard ResultArgs holding a list of UserRightOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The portal and, for the Diocese and Parish portals, the diocese or the parish.</param>
        /// <returns>The roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="400">The portal, diocese or parish is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRightRoles)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.UserRight.GetRightRolesSummary, Description = ParishAcutisSwaggerOperationDocs.UserRight.GetRightRolesDescription)]
        public async Task<IActionResult> GetRightRoles([FromQuery] UserRightPortalDTO query)
        {
            return ApiResultArgs(await service.GetRightRoleListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the dioceses for the diocese selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Diocese select of the Diocese portal.
        /// Request Flow: Client API GET -> UserRightController.GetRightDioceses() -> IUserRightService.GetRightDioceseListAsync() -> Database.
        /// Validation Details: UserRightDioceseQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.GetRightDioceseListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of UserRightDioceseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRightDioceses)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.UserRight.GetRightDiocesesSummary, Description = ParishAcutisSwaggerOperationDocs.UserRight.GetRightDiocesesDescription)]
        public async Task<IActionResult> GetRightDioceses([FromQuery] UserRightDioceseQueryDTO query)
        {
            return ApiResultArgs(await service.GetRightDioceseListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the feature tree of a portal with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: Client API GET -> UserRightController.GetRights() -> IUserRightService.GetRightsAsync() -> Database.
        /// Validation Details: UserRightScopeDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.GetRightsAsync().
        /// Response Details: Standard ResultArgs holding a UserRightsResult with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The portal, the diocese and the role.</param>
        /// <returns>The tree.</returns>
        /// <response code="200">The tree.</response>
        /// <response code="400">The portal, role or diocese is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="422">The role does not belong to the portal, or the diocese is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRights)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.UserRight.GetRightsSummary, Description = ParishAcutisSwaggerOperationDocs.UserRight.GetRightsDescription)]
        public async Task<IActionResult> GetRights([FromQuery] UserRightScopeDTO query)
        {
            return ApiResultArgs(await service.GetRightsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the main parishes for the parish selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Parish select of the Parish portal.
        /// Request Flow: Client API GET -> UserRightController.GetRightParishes() -> IUserRightService.GetRightParishListAsync() -> Database.
        /// Validation Details: UserRightParishQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.GetRightParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of UserRightParishResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and diocese values.</param>
        /// <returns>The page of parishes.</returns>
        /// <response code="200">The page of parishes.</response>
        /// <response code="400">The paging, the search or the diocese is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRightParishes)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.UserRight.GetRightParishesSummary, Description = ParishAcutisSwaggerOperationDocs.UserRight.GetRightParishesDescription)]
        public async Task<IActionResult> GetRightParishes([FromQuery] UserRightParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetRightParishListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: Client API PUT -> UserRightController.SaveRights() -> IUserRightService.SaveRightsAsync() -> Database.
        /// Validation Details: UserRightDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserRightService.SaveRightsAsync().
        /// Response Details: Standard ResultArgs holding the number of rights changed with status 200, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The portal, the diocese, the role and the rights.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The save would take away the User Rights access of the signed-in user or of the Acutis Admin role.</response>
        /// <response code="422">The role, diocese, a feature or an access right is not valid for the portal.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.SaveRights)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.UserRight.SaveRightsSummary, Description = ParishAcutisSwaggerOperationDocs.UserRight.SaveRightsDescription)]
        public async Task<IActionResult> SaveRights([FromBody] UserRightDTO input)
        {
            return ApiResultArgs(await service.SaveRightsAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
