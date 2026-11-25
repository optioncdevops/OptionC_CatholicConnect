namespace CatholicConnect.ParishAcutis.API.Controllers.CongregationUser
{
    /// <summary>
    /// API controller of the Congregation portal accounts of a congregation of the master (the Users tab of the Acutis congregation form, menu feature "Congregations",
    /// Religious Congregations RC6): Acutis onboards a congregation or a province by creating its first Provincial. Every action needs a signed-in user with the right on the
    /// feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ICongregationUserService applies the rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Congregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.CongregationUser.ControllerDescription)]
    public class CongregationUserController(ICongregationUserService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the portal accounts of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users tab list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> CongregationUserController.GetUsers() -> ICongregationUserService.GetUserListAsync() -> Database.
        /// Validation Details: CongregationUserQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationUserService.GetUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationUserResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The congregation, paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetUsers)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationUser.GetUsersSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationUser.GetUsersDescription)]
        public async Task<IActionResult> GetUsers([FromQuery] CongregationUserQueryDTO query)
        {
            return ApiResultArgs(await service.GetUserListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a Provincial of a congregation or province.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add User dialog of the Users tab (the onboarding).
        /// Request Flow: Client API POST -> CongregationUserController.SaveUser() -> ICongregationUserService.AddUserAsync() -> Database.
        /// Validation Details: CongregationUserDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationUserService.AddUserAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The congregation, names, e-mail, province and password.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such congregation.</response>
        /// <response code="409">Another account uses the e-mail.</response>
        /// <response code="422">The province is missing or not of the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationUser.SaveUserSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationUser.SaveUserDescription)]
        public async Task<IActionResult> SaveUser([FromBody] CongregationUserDTO input)
        {
            return ApiResultArgs(await service.AddUserAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of the Users tab.
        /// Request Flow: Client API PUT -> CongregationUserController.UpdateUser() -> ICongregationUserService.UpdateUserAsync() -> Database.
        /// Validation Details: CongregationUserUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationUserService.UpdateUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The account and its new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such account of the congregation.</response>
        /// <response code="409">Another account uses the e-mail.</response>
        /// <response code="422">The province is missing or not of the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationUser.UpdateUserSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationUser.UpdateUserDescription)]
        public async Task<IActionResult> UpdateUser([FromBody] CongregationUserUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateUserAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Deactivates a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Deactivate action of the Users tab.
        /// Request Flow: Client API PUT -> CongregationUserController.DeactivateUser() -> ICongregationUserService.DeactivateUserAsync() -> Database.
        /// Validation Details: CongregationUserKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationUserService.DeactivateUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The account and its congregation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deactivated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such account of the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.DeactivateUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationUser.DeactivateUserSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationUser.DeactivateUserDescription)]
        public async Task<IActionResult> DeactivateUser([FromBody] CongregationUserKeyDTO input)
        {
            return ApiResultArgs(await service.DeactivateUserAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets a new password of a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password action of the Users tab.
        /// Request Flow: Client API PUT -> CongregationUserController.ResetUserPassword() -> ICongregationUserService.ResetUserPasswordAsync() -> Database.
        /// Validation Details: CongregationUserPasswordDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationUserService.ResetUserPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The account, its congregation and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password set.</response>
        /// <response code="400">The body is invalid or the password breaks the password rules.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such account of the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.ResetUserPassword)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationUser.ResetUserPasswordSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationUser.ResetUserPasswordDescription)]
        public async Task<IActionResult> ResetUserPassword([FromBody] CongregationUserPasswordDTO input)
        {
            return ApiResultArgs(await service.ResetUserPasswordAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
