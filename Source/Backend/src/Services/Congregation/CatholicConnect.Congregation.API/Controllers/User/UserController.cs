namespace CatholicConnect.Congregation.API.Controllers.User
{
    /// <summary>
    /// API controller of the accounts a Provincial manages in the Congregation portal (Religious Congregations RC6): the Local Superiors of the houses in scope. Every action needs
    /// a Congregation token (a staff token is refused) and an active Provincial, checked fresh by FeatureAccessFilter; a Local Superior gets 403. The scope (congregation,
    /// province) comes from the token, never from the request.
    /// Service Responsibility:
    /// - IUserService applies the rules, mails the invite and reset links and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.Users, ProvincialOnly = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.User.ControllerDescription)]
    public class UserController(IUserService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users page of the portal.
        /// Request Flow: Client API GET -> UserController.GetUsers() -> IUserService.GetUserListAsync() -> Database.
        /// Validation Details: UserQueryDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of UserResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetUsers)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.User.GetUsersSummary, Description = CongregationSwaggerOperationDocs.User.GetUsersDescription)]
        public async Task<IActionResult> GetUsers([FromQuery] UserQueryDTO query)
        {
            return ApiResultArgs(await service.GetUserListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one account in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog of the Users page.
        /// Request Flow: Client API GET -> UserController.GetUser() -> IUserService.GetUserByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserByIdAsync().
        /// Response Details: Standard ResultArgs holding a UserResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The account identifier.</param>
        /// <returns>The account.</returns>
        /// <response code="200">The account.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such account in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetUser)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.User.GetUserSummary, Description = CongregationSwaggerOperationDocs.User.GetUserDescription)]
        public async Task<IActionResult> GetUser([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetUserByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a Local Superior of a house.
        /// </summary>
        /// <remarks>
        /// Purpose: The Invite User dialog of the Users page.
        /// Request Flow: Client API POST -> UserController.SaveUser() -> IUserService.AddUserAsync() -> Database.
        /// Validation Details: UserBaseDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.AddUserAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The names, e-mail and house.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created; the invite link is mailed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="409">Another account uses the e-mail.</response>
        /// <response code="422">The house is not in the Provincial's scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Congregation.SaveUser)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.User.SaveUserSummary, Description = CongregationSwaggerOperationDocs.User.SaveUserDescription)]
        public async Task<IActionResult> SaveUser([FromBody] UserBaseDTO input)
        {
            return ApiResultArgs(await service.AddUserAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of the Users page.
        /// Request Flow: Client API PUT -> UserController.UpdateUser() -> IUserService.UpdateUserAsync() -> Database.
        /// Validation Details: UserDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.UpdateUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The account and its new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such Local Superior in scope.</response>
        /// <response code="409">Another account uses the e-mail.</response>
        /// <response code="422">The house is not in the Provincial's scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.UpdateUser)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.User.UpdateUserSummary, Description = CongregationSwaggerOperationDocs.User.UpdateUserDescription)]
        public async Task<IActionResult> UpdateUser([FromBody] UserDTO input)
        {
            return ApiResultArgs(await service.UpdateUserAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Deactivates a Local Superior.
        /// </summary>
        /// <remarks>
        /// Purpose: The Deactivate action of the Users page.
        /// Request Flow: Client API PUT -> UserController.DeactivateUser() -> IUserService.DeactivateUserAsync() -> Database.
        /// Validation Details: UserIdDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.DeactivateUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The account.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deactivated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such Local Superior in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.DeactivateUser)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.User.DeactivateUserSummary, Description = CongregationSwaggerOperationDocs.User.DeactivateUserDescription)]
        public async Task<IActionResult> DeactivateUser([FromBody] UserIdDTO input)
        {
            return ApiResultArgs(await service.DeactivateUserAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Mails a new password link to a Local Superior.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password action of the Users page.
        /// Request Flow: Client API PUT -> UserController.ResetUserPassword() -> IUserService.ResetUserPasswordAsync() -> Database.
        /// Validation Details: UserIdDTOValidator runs before the action; FeatureAccessFilter checks that the caller is an active Provincial.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.ResetUserPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The account.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">A new link was mailed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="403">The caller is not a Provincial.</response>
        /// <response code="404">No such Local Superior in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Congregation.ResetUserPassword)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.User.ResetUserPasswordSummary, Description = CongregationSwaggerOperationDocs.User.ResetUserPasswordDescription)]
        public async Task<IActionResult> ResetUserPassword([FromBody] UserIdDTO input)
        {
            return ApiResultArgs(await service.ResetUserPasswordAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
